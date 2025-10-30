using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using MLEngineer.Trainer.Context;
using MLEngineer.Trainer.Models;
using MLEngineer.Trainer.Repositories;
using Spectre.Console;
var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var modelPath = builder.Configuration["ModelPath"];


builder.Services.AddDbContextFactory<MyDbContext>(opt => opt.UseNpgsql(connectionString));
builder.Services.AddTransient<MessageRepository>();
using var host = builder.Build();
var mlContext = new MLContext(42);

AnsiConsole.MarkupLine("[yellow]Загружаем данные из БД[/]");

await using var db = host.Services.GetRequiredService<MyDbContext>();
var criticalDate = DateTime.UtcNow.AddMonths(-12);
var criticalMsgCount = 5;

var messageRepository = host.Services.GetRequiredService<MessageRepository>();

var trainDataMessage = messageRepository.GetMessageData(criticalDate, criticalMsgCount);

// Подсчёт
var spamList = trainDataMessage.Result.Where(x => x.IsSpam).ToList();
var goodList = trainDataMessage.Result.Where(x => !x.IsSpam).ToList();
var spamCount = spamList.Count;
var goodCount = goodList.Count;

AnsiConsole.MarkupLine($"[yellow]Спам (true):[/] {spamCount}");
AnsiConsole.MarkupLine($"[yellow]Обычные (false):[/] {goodCount}");

var random = new Random(42);
var testFraction = 0.05;

// Балансируем данные
var minCount = Math.Min(spamCount, goodCount);
var balancedSpam = spamList.OrderBy(_ => random.Next()).Take(minCount);
var balancedNormal = goodList.OrderBy(_ => random.Next()).Take(minCount);


var balancedData = balancedSpam
    .Concat(balancedNormal)
    .OrderBy(_ => random.Next())
    .ToList();

var testCount = (int)(balancedData.Count * testFraction);
var testDataList = balancedData.Take(testCount).ToList();
var trainDataList = balancedData.Skip(testCount).ToList();

if (!trainDataList.Any(x => x.IsSpam) || trainDataList.All(x => x.IsSpam))
    throw new Exception("Train data must contain both classes.");
if (!testDataList.Any(x => x.IsSpam) || testDataList.All(x => x.IsSpam))
    throw new Exception("Test data must contain both classes.");

var trainData = mlContext.Data.LoadFromEnumerable(trainDataList);
var testData = mlContext.Data.LoadFromEnumerable(testDataList);

AnsiConsole.MarkupLine($"[green]Train: {trainDataList.Count}, Test: {testDataList.Count}[/]");

AnsiConsole.MarkupLine("[green]Запускаем AutoML для поиска лучшей модели...[/]");
var stopwatch = Stopwatch.StartNew();

// Настройка эксперимента
var experimentSettings = new BinaryExperimentSettings
{
    OptimizingMetric = BinaryClassificationMetric.PositiveRecall
};

// Запуск
var experiment = mlContext.Auto().CreateBinaryClassificationExperiment(experimentSettings);
var experimentResult = experiment.Execute(
    trainData,
    testData,
    nameof(ModelInput.IsSpam)
);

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

Directory.CreateDirectory(Directory.GetDirectoryRoot(modelPath!) ?? throw new InvalidOperationException());
mlContext.Model.Save(model, trainData.Schema, modelPath);
AnsiConsole.MarkupLine($"\n[blue]Модель сохранена:[/] {modelPath}");
AnsiConsole.MarkupLine("[green]✓ Модель готова к использованию в API![/]");