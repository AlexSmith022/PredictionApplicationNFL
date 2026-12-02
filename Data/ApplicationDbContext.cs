using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Models;

namespace NFLPredictions.Data
{
    /// <summary>Maps NFL data and ASP.NET Core Identity accounts to the same PostgreSQL database.</summary>
    public class ApplicationDbContext : IdentityDbContext
    {
        /// <summary>Creates the database context using the configured EF Core provider.</summary>
        /// <param name="options">Provider and connection options for this context.</param>
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Team> Teams { get; set; }
        public DbSet<NflGame> Games { get; set; }
        public DbSet<PredictionRecord> PredictionRecords { get; set; }
        public DbSet<SavedTeamComparison> SavedTeamComparisons { get; set; }

        /// <summary>Configures the Identity schema and the application's existing NFL relationships.</summary>
        /// <param name="modelBuilder">The builder used to configure entity mappings and indexes.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<NflGame>()
                .HasOne(g => g.HomeTeam)
                .WithMany(t => t.HomeGames)
                .HasForeignKey(g => g.HomeTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<NflGame>()
                .HasOne(g => g.AwayTeam)
                .WithMany(t => t.AwayGames)
                .HasForeignKey(g => g.AwayTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Team>()
                .HasIndex(t => t.BallDontLieId)
                .IsUnique();

            modelBuilder.Entity<NflGame>()
                .HasIndex(g => g.BallDontLieId)
                .IsUnique();

            modelBuilder.Entity<PredictionRecord>()
                .HasOne(p => p.Game)
                .WithMany()
                .HasForeignKey(p => p.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PredictionRecord>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(prediction => prediction.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SavedTeamComparison>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(comparison => comparison.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Keep the two team relationships separate and prevent deleting a team
            // while a saved comparison still refers to it.
            modelBuilder.Entity<SavedTeamComparison>()
                .HasOne(comparison => comparison.FirstTeam)
                .WithMany()
                .HasForeignKey(comparison => comparison.FirstTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SavedTeamComparison>()
                .HasOne(comparison => comparison.SecondTeam)
                .WithMany()
                .HasForeignKey(comparison => comparison.SecondTeamId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
