using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Models;

namespace StudyAbroad.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<CountryDocument> CountryDocuments => Set<CountryDocument>();
    public DbSet<CvUpload> CvUploads => Set<CvUpload>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<University> Universities => Set<University>();
    public DbSet<StudyProgram> Programs => Set<StudyProgram>();
    public DbSet<Requirement> Requirements => Set<Requirement>();
    public DbSet<Shortlist> Shortlists => Set<Shortlist>();
    public DbSet<ApplicationTracker> Applications => Set<ApplicationTracker>();
    public DbSet<TrackerDocument> TrackerDocuments => Set<TrackerDocument>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<StudentProfile>()
            .HasIndex(p => p.UserId).IsUnique();

        builder.Entity<StudentProfile>()
            .HasOne(p => p.User)
            .WithOne(u => u.Profile)
            .HasForeignKey<StudentProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Shortlist>()
            .HasIndex(s => new { s.UserId, s.RequirementId }).IsUnique();

        builder.Entity<Shortlist>()
            .HasOne(s => s.Requirement)
            .WithMany(r => r.Shortlists)
            .HasForeignKey(s => s.RequirementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ApplicationTracker>()
            .Property(a => a.Status)
            .HasConversion<string>();

        builder.Entity<ApplicationTracker>()
            .HasOne(a => a.Requirement)
            .WithMany(r => r.Applications)
            .HasForeignKey(a => a.RequirementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TrackerDocument>()
            .HasOne(d => d.Application)
            .WithMany(a => a.Documents)
            .HasForeignKey(d => d.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CountryDocument>()
            .HasOne(d => d.Country)
            .WithMany(c => c.Documents)
            .HasForeignKey(d => d.CountryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<University>()
            .HasOne(u => u.Country)
            .WithMany(c => c.Universities)
            .HasForeignKey(u => u.CountryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Requirement>()
            .HasOne(r => r.University)
            .WithMany(u => u.Requirements)
            .HasForeignKey(r => r.UniversityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Requirement>()
            .HasOne(r => r.Program)
            .WithMany(p => p.Requirements)
            .HasForeignKey(r => r.ProgramId)
            .OnDelete(DeleteBehavior.Restrict);

        // Helpful uniqueness so duplicate requirements per intake are not seeded twice
        builder.Entity<Requirement>()
            .HasIndex(r => new { r.UniversityId, r.ProgramId, r.Intake }).IsUnique();

        builder.Entity<StudyProgram>()
            .HasIndex(p => p.Name).IsUnique();

        builder.Entity<Country>()
            .HasIndex(c => c.Name).IsUnique();

        // Store money as decimal with explicit precision (EF Core 8 warnings otherwise)
        builder.Entity<Country>().Property(c => c.RequiredFundsUsd).HasPrecision(12, 2);
        builder.Entity<Country>().Property(c => c.LivingCostPerYearUsd).HasPrecision(12, 2);
        builder.Entity<Country>().Property(c => c.VisaFeeUsd).HasPrecision(12, 2);
        builder.Entity<Requirement>().Property(r => r.TuitionPerYearUsd).HasPrecision(12, 2);
        builder.Entity<StudentProfile>().Property(p => p.AnnualBudgetUsd).HasPrecision(12, 2);
    }
}
