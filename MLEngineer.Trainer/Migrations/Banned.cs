using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace MLEngineer.Trainer.Migrations;

[Table("banned")]
[Index("BannedBy", Name = "banned_banned_by_idx")]
[Index("BannedInChatId", Name = "banned_banned_in_chat_id_idx")]
[Index("BannedUserId", Name = "banned_banned_user_id_idx", IsUnique = true)]
[Index("MessageId", Name = "banned_message_id_idx")]
public class Banned
{
    [Key] [Column("id")] public long Id { get; set; }

    [Column("message_id")] public int? MessageId { get; set; }

    [Column("message_text")] public string? MessageText { get; set; }

    [Column("banned_user_id")] public long BannedUserId { get; set; }

    [Column("banned_at")] public DateTime BannedAt { get; set; }

    [Column("banned_in_chat_id")] public long? BannedInChatId { get; set; }

    [Column("banned_in_chat_username")] public string? BannedInChatUsername { get; set; }

    [Column("banned_by")] public long BannedBy { get; set; }

    [ForeignKey("BannedBy")]
    [InverseProperty("BannedBannedByNavigations")]
    public virtual User BannedByNavigation { get; set; } = null!;

    [ForeignKey("BannedUserId")]
    [InverseProperty("BannedBannedUser")]
    public virtual User BannedUser { get; set; } = null!;
}