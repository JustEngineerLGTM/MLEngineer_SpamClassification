using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace MLEngineer.Trainer.Migrations;

[Table("message")]
[Index("ChatId", "MessageId", Name = "message_chat_id_message_id_uindex", IsUnique = true)]
[Index("UserId", Name = "message_user_id_index")]
public class Message
{
    [Key] [Column("id")] public long Id { get; set; }

    [Column("chat_id")] public long ChatId { get; set; }

    [Column("message_id")] public int MessageId { get; set; }

    [Column("user_id")] public long UserId { get; set; }

    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [Column("text")] public string? Text { get; set; }

    [Column("raw_message", TypeName = "jsonb")]
    public string? RawMessage { get; set; }

    [InverseProperty("Message")] public virtual FalseNegativeMessage? FalseNegativeMessage { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Messages")]
    public virtual User User { get; set; } = null!;
}