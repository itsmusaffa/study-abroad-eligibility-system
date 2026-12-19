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
    public DbSet<Mentor> Mentors => Set<Mentor>();
    public DbSet<MentorBooking> MentorBookings => Set<MentorBooking>();
    public DbSet<MentorRating> MentorRatings => Set<MentorRating>();
    public DbSet<MentorMessage> MentorMessages => Set<MentorMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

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

        builder.Entity<Requirement>()
            .HasIndex(r => new { r.UniversityId, r.ProgramId, r.Intake }).IsUnique();

        builder.Entity<StudyProgram>()
            .HasIndex(p => p.Name).IsUnique();

        builder.Entity<Country>()
            .HasIndex(c => c.Name).IsUnique();

        builder.Entity<Country>().Property(c => c.RequiredFundsUsd).HasPrecision(12, 2);
        builder.Entity<Country>().Property(c => c.LivingCostPerYearUsd).HasPrecision(12, 2);
        builder.Entity<Country>().Property(c => c.VisaFeeUsd).HasPrecision(12, 2);
        builder.Entity<Requirement>().Property(r => r.TuitionPerYearUsd).HasPrecision(12, 2);
        builder.Entity<StudentProfile>().Property(p => p.AnnualBudgetUsd).HasPrecision(12, 2);

        builder.Entity<AuditLog>()
            .HasIndex(l => l.TimestampUtc);
        builder.Entity<AuditLog>()
            .HasIndex(l => l.ActorUserId);
        builder.Entity<AuditLog>()
            .HasIndex(l => l.EventType);
        builder.Entity<AuditLog>()
            .HasIndex(l => new { l.EntityType, l.EntityId });
    }
}
