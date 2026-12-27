using Arpg.Api.Accounts;
using Arpg.Api.Market;
using Arpg.Api.Saves;
using Arpg.Api.Sessions;
using ArpgBase.Authority;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Persistence;

public sealed class ArpgDatabase(DbContextOptions<ArpgDatabase> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountSession> Sessions => Set<AccountSession>();
    public DbSet<AccountSave> AccountSaves => Set<AccountSave>();
    public DbSet<SavedCharacter> Characters => Set<SavedCharacter>();
    public DbSet<GroundItem> GroundItems => Set<GroundItem>();
    public DbSet<StoredTrade> Trades => Set<StoredTrade>();
    public DbSet<StoredListing> MarketListings => Set<StoredListing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");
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
            save.Property(entry => entry.LastRequestId).HasColumnName("last_request_id");
            save.Property(entry => entry.Stash).HasColumnName("stash").HasColumnType("jsonb");
            save.Property(entry => entry.Currencies).HasColumnName("currencies").HasColumnType("jsonb");
            save.Property(entry => entry.Wallet).HasColumnName("wallet").HasColumnType("jsonb");
            save.Property(entry => entry.LastReply).HasColumnName("last_reply");
            save.Property(entry => entry.Ledger).HasColumnName("ledger").HasColumnType("jsonb");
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
                .HasMaxLength(AccountAuthority.MaximumNameLength);
            character.Property(entry => entry.ClassId).HasColumnName("class_id");
            character.Property(entry => entry.Level).HasColumnName("level");
            character.Property(entry => entry.Content).HasColumnName("content").HasColumnType("jsonb");
            character.Property(entry => entry.CreatedAt).HasColumnName("created_at");
            character.Property(entry => entry.UpdatedAt).HasColumnName("updated_at");
            character.Property(entry => entry.ArchivedAt).HasColumnName("archived_at");
            character.HasOne<Account>().WithMany().HasForeignKey(entry => entry.AccountId);
        });
        modelBuilder.Entity<GroundItem>(groundItem =>
        {
            groundItem.ToTable("ground_items");
            groundItem.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
            groundItem.Property(entry => entry.Content).HasColumnName("content").HasColumnType("jsonb");
            groundItem.Property(entry => entry.ExpiresAt).HasColumnName("expires_at");
            groundItem.HasIndex(entry => entry.ExpiresAt);
        });
        modelBuilder.Entity<StoredTrade>(trade =>
        {
            trade.ToTable("trades");
            trade.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
            trade.Property(entry => entry.AccountId).HasColumnName("account_id");
            trade.Property(entry => entry.Content).HasColumnName("content").HasColumnType("jsonb");
            trade.Property(entry => entry.CreatedAt).HasColumnName("created_at");
            trade.HasIndex(entry => entry.AccountId);
            trade.HasOne<Account>().WithMany().HasForeignKey(entry => entry.AccountId);
        });
        modelBuilder.Entity<StoredListing>(listing =>
        {
            listing.ToTable(
                "market_listings", table => table.HasCheckConstraint("CK_market_listings_price", "price > 0"));
            listing.Property(entry => entry.Id).HasColumnName("id").ValueGeneratedNever();
            listing.Property(entry => entry.AccountId).HasColumnName("account_id");
            listing.Property(entry => entry.ItemId).HasColumnName("item_id");
            listing.Property(entry => entry.SellerName)
                .HasColumnName("seller_name")
                .HasMaxLength(AccountAuthority.MaximumNameLength);
            listing.Property(entry => entry.Content).HasColumnName("content").HasColumnType("jsonb");
            listing.Property(entry => entry.Slot).HasColumnName("slot").HasConversion<string>();
            listing.Property(entry => entry.RarityId).HasColumnName("rarity_id");
            listing.Property(entry => entry.ItemLevel).HasColumnName("item_level");
            listing.Property(entry => entry.SearchText).HasColumnName("search_text");
            listing.Property(entry => entry.Price).HasColumnName("price");
            listing.Property(entry => entry.CurrencyId).HasColumnName("currency_id");
            listing.Property(entry => entry.CreatedAt).HasColumnName("created_at");
            listing.Property(entry => entry.ExpiresAt).HasColumnName("expires_at");
            listing.Property(entry => entry.SoldAt).HasColumnName("sold_at");
            listing.HasIndex(entry => entry.AccountId);
            listing.HasIndex(entry => entry.ItemId).IsUnique().HasFilter("sold_at IS NULL");
            listing.HasIndex(entry => entry.CreatedAt).HasFilter("sold_at IS NULL");
            listing.HasIndex(entry => entry.Price).HasFilter("sold_at IS NULL");
            listing.HasIndex(entry => entry.ItemLevel).HasFilter("sold_at IS NULL");
            listing.HasIndex(entry => entry.SearchText).HasMethod("gin").HasOperators("gin_trgm_ops");
            listing.HasOne<Account>().WithMany().HasForeignKey(entry => entry.AccountId);
        });
    }
}
