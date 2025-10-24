using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MLEngineer.Trainer.Migrations;

[Table("false_positive_users")]
public sealed class FalsePositiveUser
{
    [Key] [Column("user_id")] public long UserId { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("FalsePositiveUser")]
    public User User { get; set; } = null!;
}