using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Infrastructure.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public virtual DbSet<Benefit> Benefits { get; set; }
        public virtual DbSet<Rule> Rules { get; set; }
        public virtual DbSet<Profile> Profiles { get; set; }
        public virtual DbSet<Result> Results { get; set; }
        public virtual DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Benefit>(entity =>
            {
                entity.HasKey(e => e.Id).HasName("PK_Benefit");
            });

            builder.Entity<Rule>(entity =>
            {
                entity.HasKey(e => e.Id).HasName("PK_Rule");

                entity.Property(e => e.Value).IsRequired();

                entity.HasOne(e => e.Benefit)
                    .WithMany(e => e.Rules)
                    .HasForeignKey(e => e.BenefitId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Profile>(entity =>
            {
                entity.HasKey(e => e.Id).HasName("PK_Profile");

                entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);

                // Projektplan 4.2: genau ein Profil pro Benutzer.
                entity.HasIndex(e => e.UserId)
                    .IsUnique()
                    .HasDatabaseName("IX_Profiles_UserId");

                entity.Property(e => e.GrossSalary).HasPrecision(10, 2);
                // CommuteKm is an int on Profile, so no precision here.

                entity.HasOne<ApplicationUser>()
                    .WithOne()
                    .HasForeignKey<Profile>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Result>(entity =>
            {
                entity.HasKey(e => e.Id).HasName("PK_Result");

                entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);

                // Eingaben/Treffer werden als JSON gespeichert (Projektplan 4.2),
                // jsonb hält sie in Postgres durchsuchbar und validiert beim Schreiben.
                entity.Property(e => e.Inputs).IsRequired().HasColumnType("jsonb");
                entity.Property(e => e.SearchOutputs).IsRequired().HasColumnType("jsonb");

                // UTC speichern, timestamptz zurückgeben -> keine Zeitzonen-Drift.
                entity.Property(e => e.CreatedAt).IsRequired().HasColumnType("timestamp with time zone");

                // "Eigene Ergebnisse lesen" (4.3) filtert immer nach UserId.
                entity.HasIndex(e => e.UserId).HasDatabaseName("IX_Results_UserId");

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.Id).HasName("PK_AuditLog");

                entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);

                entity.Property(e => e.Time).IsRequired().HasColumnType("timestamp with time zone");

                entity.HasIndex(e => e.UserId).HasDatabaseName("IX_AuditLogs_UserId");
                entity.HasIndex(e => e.Time).HasDatabaseName("IX_AuditLogs_Time");

                // AuditLog.UserId is a required FK, so SetNull is not allowed here;
                // deleting the account takes its audit entries with it.
                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}