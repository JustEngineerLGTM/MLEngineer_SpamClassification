using Microsoft.EntityFrameworkCore;
using MLEngineer.Trainer.Context;
using MLEngineer.Trainer.Models;
namespace MLEngineer.Trainer.Repositories;

public class MessageRepository(IDbContextFactory<MyDbContext> dbContextFactory)
{
    public async Task<List<ModelInput>> GetMessageData(DateTime criticalDate, int criticalMsgCount)
    {
        await using var db = dbContextFactory.CreateDbContext();

        var messages = await db.Messages
            .Where(m => m.Text != null && m.CreatedAt >= criticalDate)
            .AsNoTracking()
            .ToListAsync();

        var falseNegatives = (await db.FalseNegativeMessages
                .AsNoTracking()
                .Select(fn => new
                {
                    fn.ChatId, fn.MessageId
                })
                .ToListAsync())
            .Select(fn => (fn.ChatId, fn.MessageId))
            .ToHashSet();

        var bannedByBot = (await db.BannedByBot
                .AsNoTracking()
                .Select(b => new
                {
                    ChatId = b.BannedInChatId, b.MessageId
                })
                .ToListAsync())
            .Select(b => (b.ChatId, b.MessageId))
            .ToHashSet();

        var falsePositiveUserIds = (await db.FalsePositiveUsers
                .AsNoTracking()
                .Select(fpu => fpu.UserId)
                .ToListAsync())
            .ToHashSet();

        var falsePositiveTexts = (await db.FalsePositiveMessages
                .AsNoTracking()
                .Select(fpm => fpm.Text)
                .ToListAsync())
            .ToHashSet();

        var banneds = await db.Banned
            .Where(b => b.BannedAt >= criticalDate)
            .AsNoTracking()
            .ToListAsync();

        // Отфильтруем забаненных
        var reallyBanned = banneds
            .Where(b =>
                !falsePositiveUserIds.Contains(b.BannedUserId) &&
                !falsePositiveTexts.Any(fpm => b.MessageText != null && b.MessageText.StartsWith(fpm))
            );

        // Создаём HashSet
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
                Text = x.Text, IsSpam = true, LessThanNMessages = x.LessThanNMessages, EmojisCount = x.MoreThanNEmojis
            });

        // Добавляем тексты из забаненных
        var spamFromBanned = enumerable
            .Where(rb => !string.IsNullOrWhiteSpace(rb.MessageText))
            .Select(rb =>
            {
                var emojiCount = rb.MessageText!.EnumerateRunes().Count(c => c.Value is >= 0x1F300 and <= 0x1F9FF);
                return new ModelInput
                {
                    Text = rb.MessageText!, IsSpam = true, LessThanNMessages = true, EmojisCount = emojiCount
                };
            });

        var spamList = spamFromMessages.Concat(spamFromBanned).Distinct();

        var goodList = raw
            .Where(x => !x.Spam)
            .Select(x => new ModelInput
            {
                Text = x.Text, IsSpam = false, LessThanNMessages = x.LessThanNMessages, EmojisCount = x.MoreThanNEmojis
            });

        return spamList.Concat(goodList).ToList();
    }
}