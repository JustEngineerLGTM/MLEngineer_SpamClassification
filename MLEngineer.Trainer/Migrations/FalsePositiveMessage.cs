using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace MLEngineer.Trainer.Migrations;

[Keyless]
[Table("false_positive_messages")]
[Index("Text", Name = "idx_false_positive_messages_text", IsUnique = true)]
public class FalsePositiveMessage
{
    [Column("text")] public string Text { get; set; } = null!;
}