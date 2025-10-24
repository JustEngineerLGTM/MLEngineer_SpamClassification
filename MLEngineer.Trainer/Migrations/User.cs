using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace MLEngineer.Trainer.Migrations;

[Table("user")]
[Index("BannedAt", Name = "user_banned_at_idx")]
[Index("BannedBy", Name = "user_banned_by_index")]
[Index("Username", Name = "user_username_index")]
public class User
{
    [Key] [Column("id")] public long Id { get; set; }

    [Column("username")] public string? Username { get; set; }

    [Column("banned_by")] public long? BannedBy { get; set; }

    [Column("banned_at")] public DateTime? BannedAt { get; set; }

    [Column("ban_reason")] public string? BanReason { get; set; }

    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [InverseProperty("BannedByNavigation")]
    public virtual ICollection<Banned> BannedBannedByNavigations { get; set; } = new List<Banned>();

    [InverseProperty("BannedUser")] public virtual Banned? BannedBannedUser { get; set; }

    [InverseProperty("BannedUser")]
    public virtual ICollection<BannedByBot> BannedByBots { get; set; } = new List<BannedByBot>();

    [ForeignKey("BannedBy")]
    [InverseProperty("InverseBannedByNavigation")]
    public virtual User? BannedByNavigation { get; set; }

    [InverseProperty("User")] public virtual FalsePositiveUser? FalsePositiveUser { get; set; }

    [InverseProperty("BannedByNavigation")]
    public virtual ICollection<User> InverseBannedByNavigation { get; set; } = new List<User>();

    [InverseProperty("User")] public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}