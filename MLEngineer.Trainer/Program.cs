using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using MLEngineer.Trainer.Context;
using MLEngineer.Trainer.Models;
using Spectre.Console;
var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<MyDbContext>(opt => opt.UseNpgsql(connectionString));

using var host = builder.Build();
var mlContext = new MLContext(42);

AnsiConsole.MarkupLine("[yellow]Загружаем данные из БД[/]");

await using var db = host.Services.GetRequiredService<MyDbContext>();
var criticalDate = DateTime.UtcNow.AddMonths(-6);
var criticalMsgCount = 5;


// Загружаем только необходимые данные
var messages = db.Messages
    .Where(m => m.Text != null && m.CreatedAt >= criticalDate)
    .AsNoTracking()
    .ToList();

var falseNegatives = db.FalseNegativeMessages
    .AsNoTracking()
    .Select(fn => new
    {
        fn.ChatId, fn.MessageId
    })
    .ToList()
    .Select(fn => (fn.ChatId, fn.MessageId))
    .ToHashSet();

var bannedByBot = db.BannedByBot
    .AsNoTracking()
    .Select(b => new
    {
        ChatId = b.BannedInChatId, b.MessageId
    })
    .ToList()
    .Select(b => (b.ChatId, b.MessageId))
    .ToHashSet();

var falsePositiveUserIds = db.FalsePositiveUsers
    .AsNoTracking()
    .Select(fpu => fpu.UserId)
    .ToHashSet();

var falsePositiveTexts = db.FalsePositiveMessages
    .AsNoTracking()
    .Select(fpm => fpm.Text)
    .ToHashSet();

var banneds = db.Banned
    .Where(b => b.BannedAt >= criticalDate)
    .AsNoTracking()
    .ToList();

// Отфильтруем реально забаненных
var reallyBanned = banneds
    .Where(b =>
        !falsePositiveUserIds.Contains(b.BannedUserId) &&
        !falsePositiveTexts.Any(fpm => b.MessageText != null && b.MessageText.StartsWith(fpm))
    );

// Создаём HashSet для быстрой проверки
var enumerable = reallyBanned.ToList();
var reallyBannedSet = enumerable
    .Select(rb => (rb.MessageId, ChatId: rb.BannedInChatId))
    .ToHashSet();

var reallyBannedTexts = enumerable
    .Where(rb => rb.MessageText != null)
    .Select(rb => rb.MessageText!)
    .ToHashSet();

// Активность пользователей
var messageCountsByUser = messages
    .GroupBy(m => m.UserId)
    .ToDictionary(g => g.Key, g => g.Count());

// Основная логика
var mixedRaw = messages
    .Select(m =>
    {
        var lessThanN = !messageCountsByUser.TryGetValue(m.UserId, out var count) || count < criticalMsgCount;
        var emojiCount = m.Text!.EnumerateRunes().Count(c => c.Value is >= 0x1F300 and <= 0x1F9FF);

        return new
        {
            Text = m.Text!,
            m.UserId,
            m.ChatId,
            m.MessageId,
            LessThanNMessages = lessThanN,
            MoreThanNEmojis = emojiCount,
            Spam =
                falseNegatives.Contains((m.ChatId, m.MessageId)) ||
                bannedByBot.Contains((m.ChatId, m.MessageId)) ||
                reallyBannedSet.Contains((m.MessageId, m.ChatId)) ||
                reallyBannedTexts.Contains(m.Text!)
        };
    });

// Формируем входные данные
var raw = mixedRaw.ToList();
var spamFromMessages = raw
    .Where(x => x.Spam)
    .Select(x => new ModelInput
    {
        Text = x.Text,
        Label = true,
        //LessThanNMessages = x.LessThanNMessages,
        EmojisCount = x.MoreThanNEmojis
    });

// Добавляем тексты из забаненных
var spamFromBanned = enumerable
    .Where(rb => !string.IsNullOrWhiteSpace(rb.MessageText))
    .Select(rb =>
    {
        var emojiCount = rb.MessageText!.EnumerateRunes().Count(c => c.Value is >= 0x1F300 and <= 0x1F9FF);
        return new ModelInput
        {
            Text = rb.MessageText!,
            Label = true,
            //LessThanNMessages = true, 
            EmojisCount = emojiCount
        };
    });

var spamList = spamFromMessages.Concat(spamFromBanned).Distinct();

var goodList = raw
    .Where(x => !x.Spam)
    .Select(x => new ModelInput
    {
        Text = x.Text,
        Label = false,
        //LessThanNMessages = x.LessThanNMessages,
        EmojisCount = x.MoreThanNEmojis
    });

// Подсчёт
var modelInputs = spamList.ToList();
var spamCount = modelInputs.Count;
var inputs = goodList.ToList();
var goodCount = inputs.Count;

AnsiConsole.MarkupLine($"[yellow]Спам (true):[/] {spamCount}");
AnsiConsole.MarkupLine($"[yellow]Обычные (false):[/] {goodCount}");

var random = new Random(42);
var testFraction = 0.2;

// Балансируем данные
var minCount = Math.Min(spamCount, goodCount);
var balancedSpam = modelInputs.OrderBy(_ => random.Next()).Take(minCount);
var balancedNormal = inputs.OrderBy(_ => random.Next()).Take(minCount);


var balancedData = balancedSpam
    .Concat(balancedNormal)
    .OrderBy(_ => random.Next())
    .ToList();

var testCount = (int)(balancedData.Count * testFraction);
var testDataList = balancedData.Take(testCount).ToList();
var trainDataList = balancedData.Skip(testCount).ToList();

if (!trainDataList.Any(x => x.Label) || trainDataList.All(x => x.Label))
    throw new Exception("Train data must contain both classes.");
if (!testDataList.Any(x => x.Label) || testDataList.All(x => x.Label))
    throw new Exception("Test data must contain both classes.");

var trainData = mlContext.Data.LoadFromEnumerable(trainDataList);
var testData = mlContext.Data.LoadFromEnumerable(testDataList);

AnsiConsole.MarkupLine($"[green]Train: {trainDataList.Count}, Test: {testDataList.Count}[/]");

AnsiConsole.MarkupLine("[green]Запускаем AutoML для поиска лучшей модели...[/]");
var stopwatch = Stopwatch.StartNew();

// Настройка эксперимента
var experimentSettings = new BinaryExperimentSettings
{
    MaxExperimentTimeInSeconds = 600,
    OptimizingMetric = BinaryClassificationMetric.F1Score
};

// Запуск
var experiment = mlContext.Auto().CreateBinaryClassificationExperiment(experimentSettings);
var experimentResult = experiment.Execute(
    trainData,
    testData);

AnsiConsole.MarkupLine(
    $"[yellow]Время обучения: {stopwatch.Elapsed.TotalSeconds:F2} сек ({stopwatch.Elapsed:mm\\:ss\\.fff})[/]");

var model = experimentResult.BestRun.Model;
var metrics = experimentResult.BestRun.ValidationMetrics;

AnsiConsole.MarkupLine($"\n[cyan]Лучший алгоритм:[/] [green]{experimentResult.BestRun.TrainerName}[/]");

AnsiConsole.MarkupLine("\n[bold cyan]=== Результаты на тестовых данных ===[/]");
AnsiConsole.MarkupLine($"F1: [green]{metrics.F1Score:P2}[/]");
AnsiConsole.MarkupLine($"Accuracy: [green]{metrics.Accuracy:P2}[/]");
AnsiConsole.MarkupLine($"Precision: [green]{metrics.PositivePrecision:P2}[/]");
AnsiConsole.MarkupLine($"Recall: [green]{metrics.PositiveRecall:P2}[/]");
AnsiConsole.MarkupLine($"AUC: [green]{metrics.AreaUnderRocCurve:P2}[/]");

var confusionMatrix = metrics.ConfusionMatrix;
AnsiConsole.MarkupLine("\n[bold magenta]=== Confusion Matrix ===[/]");
var counts = confusionMatrix.Counts;

if (counts.Count >= 2 && counts[0].Count >= 2 && counts[1].Count >= 2)
{
    AnsiConsole.MarkupLine($"True Negatives: [blue]{counts[0][0]:F0}[/]");
    AnsiConsole.MarkupLine($"False Positives: [red]{counts[0][1]:F0}[/]");
    AnsiConsole.MarkupLine($"False Negatives: [red]{counts[1][0]:F0}[/]");
    AnsiConsole.MarkupLine($"True Positives: [blue]{counts[1][1]:F0}[/]");
}

var modelPath = "./Models/model.zip";
mlContext.Model.Save(model, trainData.Schema, modelPath);
AnsiConsole.MarkupLine($"\n[blue]Модель сохранена:[/] {modelPath}");
AnsiConsole.MarkupLine("[green]✓ Модель готова к использованию в API![/]");