using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace MLEngineer.Trainer.Migrations;

[PrimaryKey("ChatId", "MessageId")]
[Table("false_negative_messages")]
public sealed class FalseNegativeMessage
{
    [Key] [Column("chat_id")] public long ChatId { get; set; }

    [Key] [Column("message_id")] public int MessageId { get; set; }

    [ForeignKey("ChatId, MessageId")]
    [InverseProperty("FalseNegativeMessage")]
    public Message Message { get; set; } = null!;
}