using Arpg.Api.Accounts;
using Arpg.Api.Saves;
using Arpg.Api.Sessions;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Persistence;

public sealed class ArpgDatabase(DbContextOptions<ArpgDatabase> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountSession> Sessions => Set<AccountSession>();
    public DbSet<AccountSave> AccountSaves => Set<AccountSave>();
    public DbSet<SavedCharacter> Characters => Set<SavedCharacter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(account =>
        {
            account.ToTable("accounts");
            account.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
            account.Property(entry => entry.Name).HasColumnName("name").HasMaxLength(CredentialRules.MaximumNameLength);
            account.Property(entry => entry.NormalizedName)
                .HasColumnName("normalized_name")
                .HasMaxLength(CredentialRules.MaximumNameLength);
            account.Property(entry => entry.PasswordHash).HasColumnName("password_hash");
            account.Property(entry => entry.CreatedAt).HasColumnName("created_at");
            account.HasIndex(entry => entry.NormalizedName).IsUnique();
        });
        modelBuilder.Entity<AccountSession>(session =>
        {
            session.ToTable("sessions");
            session.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
            session.Property(entry => entry.AccountId).HasColumnName("account_id");
            session.Property(entry => entry.TokenHash).HasColumnName("token_hash");
            session.Property(entry => entry.CreatedAt).HasColumnName("created_at");
            session.Property(entry => entry.ExpiresAt).HasColumnName("expires_at");
            session.HasIndex(entry => entry.TokenHash).IsUnique();
            session.HasOne(entry => entry.Account).WithMany().HasForeignKey(entry => entry.AccountId);
        });
        modelBuilder.Entity<AccountSave>(save =>
        {
            save.ToTable("account_saves");
            save.HasKey(entry => entry.AccountId);
            save.Property(entry => entry.AccountId).HasColumnName("account_id").ValueGeneratedNever();
            save.Property(entry => entry.Revision).HasColumnName("revision");
            save.Property(entry => entry.LastBatchId).HasColumnName("last_batch_id");
            save.Property(entry => entry.Stash).HasColumnName("stash").HasColumnType("jsonb");
            save.Property(entry => entry.Currencies).HasColumnName("currencies").HasColumnType("jsonb");
            save.Property(entry => entry.Wallet).HasColumnName("wallet").HasColumnType("jsonb");
            save.Property(entry => entry.UpdatedAt).HasColumnName("updated_at");
            save.HasOne<Account>().WithOne().HasForeignKey<AccountSave>(entry => entry.AccountId);
        });
        modelBuilder.Entity<SavedCharacter>(character =>
        {
            character.ToTable("characters");
            character.HasKey(entry => new { entry.AccountId, entry.Id });
            character.Property(entry => entry.AccountId).HasColumnName("account_id");
            character.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
            character.Property(entry => entry.Name)
                .HasColumnName("name")
                .HasMaxLength(CharacterDocumentReader.MaximumNameLength);
            character.Property(entry => entry.ClassId).HasColumnName("class_id");
            character.Property(entry => entry.Level).HasColumnName("level");
            character.Property(entry => entry.Content).HasColumnName("content").HasColumnType("jsonb");
            character.Property(entry => entry.CreatedAt).HasColumnName("created_at");
            character.Property(entry => entry.UpdatedAt).HasColumnName("updated_at");
            character.Property(entry => entry.ArchivedAt).HasColumnName("archived_at");
            character.HasOne<Account>().WithMany().HasForeignKey(entry => entry.AccountId);
        });
    }
}
