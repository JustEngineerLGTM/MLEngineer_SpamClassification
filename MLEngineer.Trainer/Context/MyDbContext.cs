using Microsoft.EntityFrameworkCore;
using MLEngineer.Trainer.Migrations;
namespace MLEngineer.Trainer.Context;

public partial class MyDbContext : DbContext
{
    public MyDbContext()
    {
    }

    public MyDbContext(DbContextOptions<MyDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Banned> Banned { get; set; }

    public virtual DbSet<BannedByBot> BannedByBot { get; set; }

    public virtual DbSet<FalseNegativeMessage> FalseNegativeMessages { get; set; }

    public virtual DbSet<FalsePositiveMessage> FalsePositiveMessages { get; set; }

    public virtual DbSet<FalsePositiveUser> FalsePositiveUsers { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https: //go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Username=postgres;Password=postgres;Database=mydb");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("uuid-ossp");

        modelBuilder.Entity<Banned>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("banned_pkey");

            entity.HasOne(d => d.BannedByNavigation).WithMany(p => p.BannedBannedByNavigations)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("banned_banned_by_fkey");

            entity.HasOne(d => d.BannedUser).WithOne(p => p.BannedBannedUser)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("banned_banned_user_id_fkey");
        });

        modelBuilder.Entity<BannedByBot>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("banned_by_bot_pkey");

            entity.HasOne(d => d.BannedUser).WithMany(p => p.BannedByBots)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("banned_by_bot_banned_user_id_fkey");
        });

        modelBuilder.Entity<FalseNegativeMessage>(entity =>
        {
            entity.HasKey(e => new
            {
                e.ChatId, e.MessageId
            }).HasName("false_negative_messages_pkey");

            entity.HasOne(d => d.Message).WithOne(p => p.FalseNegativeMessage)
                .HasPrincipalKey<Message>(p => new
                {
                    p.ChatId, p.MessageId
                })
                .HasForeignKey<FalseNegativeMessage>(d => new
                {
                    d.ChatId, d.MessageId
                })
                .HasConstraintName("false_negative_messages_chat_id_message_id_fkey");
        });

        modelBuilder.Entity<FalsePositiveUser>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("false_positive_users_pkey");

            entity.Property(e => e.UserId).ValueGeneratedNever();

            entity.HasOne(d => d.User).WithOne(p => p.FalsePositiveUser)
                .HasConstraintName("false_positive_users_user_id_fkey");
        });
        

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("message_pkey");

            entity.HasIndex(e => e.RawMessage, "message_raw_message_idx").HasMethod("gin");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("timezone('utc'::text, now())");

            entity.HasOne(d => d.User).WithMany(p => p.Messages).HasConstraintName("message_user_id_fkey");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("user_pkey");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("timezone('utc'::text, now())");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("timezone('utc'::text, now())");

            entity.HasOne(d => d.BannedByNavigation).WithMany(p => p.InverseBannedByNavigation)
                .HasConstraintName("user_banned_by_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}