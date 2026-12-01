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
        }
    }
}