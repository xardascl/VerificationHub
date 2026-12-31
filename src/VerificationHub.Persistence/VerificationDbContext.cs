using Microsoft.EntityFrameworkCore;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Persistence;

public sealed class VerificationDbContext(DbContextOptions<VerificationDbContext> options) : DbContext(options)
{
    public DbSet<VerificationCase> VerificationCases => Set<VerificationCase>();
    public DbSet<PassportDocument> PassportDocuments => Set<PassportDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<VerificationCase>();
        entity.ToTable("VerificationCases");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.FirstName).HasMaxLength(VerificationCaseLimits.NameMaxLength).IsRequired();
        entity.Property(x => x.LastName).HasMaxLength(VerificationCaseLimits.NameMaxLength).IsRequired();
        entity.Property(x => x.Patronymic).HasMaxLength(VerificationCaseLimits.NameMaxLength);
        entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

        var document = modelBuilder.Entity<PassportDocument>();
        document.ToTable("PassportDocuments");
        document.HasKey(x => x.CaseId);
        document.HasOne<VerificationCase>().WithOne().HasForeignKey<PassportDocument>(x => x.CaseId);
        document.HasIndex(x => x.CreationKey).IsUnique();
        document.Property(x => x.CreationHash).HasMaxLength(64).IsRequired();
        document.Property(x => x.PassportSeries).HasMaxLength(4).IsRequired();
        document.Property(x => x.PassportNumber).HasMaxLength(6).IsRequired();
        document.Property(x => x.IssuedBy).HasMaxLength(300).IsRequired();
        document.Property(x => x.DivisionCode).HasMaxLength(7).IsRequired();
        document.Property(x => x.Image).IsRequired();
        document.Property(x => x.Issues).HasMaxLength(300).IsRequired();
        document.Property(x => x.Revision).IsConcurrencyToken();
    }
}
