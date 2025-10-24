using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace MLEngineer.Trainer.Migrations;

[Table("banned_by_bot")]
[Index("BannedInChatId", Name = "banned_by_bot_banned_in_chat_id_idx")]
[Index("BannedUserId", Name = "banned_by_bot_banned_user_id_idx")]
[Index("MessageId", Name = "banned_by_bot_message_id_idx")]
public class BannedByBot
{
    [Key] [Column("id")] public long Id { get; set; }

    [Column("message_id")] public int? MessageId { get; set; }

    [Column("message_text")] public string? MessageText { get; set; }

    [Column("banned_user_id")] public long BannedUserId { get; set; }

    [Column("banned_at")] public DateTime BannedAt { get; set; }

    [Column("banned_in_chat_id")] public long? BannedInChatId { get; set; }

    [Column("banned_in_chat_username")] public string? BannedInChatUsername { get; set; }

    [ForeignKey("BannedUserId")]
    [InverseProperty("BannedByBots")]
    public virtual User BannedUser { get; set; } = null!;
}