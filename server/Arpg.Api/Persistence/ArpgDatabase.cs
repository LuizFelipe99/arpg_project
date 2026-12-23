using Arpg.Api.Accounts;
using Arpg.Api.Sessions;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Persistence;

public sealed class ArpgDatabase(DbContextOptions<ArpgDatabase> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountSession> Sessions => Set<AccountSession>();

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
    }
}
