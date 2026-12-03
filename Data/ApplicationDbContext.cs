using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Models;

namespace NFLPredictions.Data
{
    /// <summary>
    /// Maps NFL data, scouting notes, and Identity accounts to PostgreSQL.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext
    {
        /// <summary>Creates the context with the configured database provider.</summary>
        /// <param name="options">The provider and configuration options for the database context.</param>
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        /// <summary>The teams stored in the database.</summary>
        public DbSet<Team> Teams { get; set; }
        /// <summary>The schedule and results stored in the database.</summary>
        public DbSet<NflGame> Games { get; set; }
        /// <summary>The saved predictions stored in the database.</summary>
        public DbSet<PredictionRecord> PredictionRecords { get; set; }
        /// <summary>The saved comparison records stored in the database.</summary>
        public DbSet<SavedTeamComparison> SavedTeamComparisons { get; set; }
        /// <summary>The private notes stored in the database.</summary>
        public DbSet<TeamScoutingNote> TeamScoutingNotes { get; set; }

        /// <summary>Configures game participants, record ownership, and deletion rules.</summary>
        /// <param name="modelBuilder">The builder used to map entities and relationships.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<NflGame>()
                .HasOne(game => game.HomeTeam)
                .WithMany(team => team.HomeGames)
                .HasForeignKey(game => game.HomeTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<NflGame>()
                .HasOne(game => game.AwayTeam)
                .WithMany(team => team.AwayGames)
                .HasForeignKey(game => game.AwayTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Team>()
                .HasIndex(team => team.BallDontLieId)
                .IsUnique();

            modelBuilder.Entity<NflGame>()
                .HasIndex(game => game.BallDontLieId)
                .IsUnique();

            modelBuilder.Entity<PredictionRecord>()
                .HasOne(prediction => prediction.Game)
                .WithMany()
                .HasForeignKey(prediction => prediction.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            // Keep prediction records associated with their creator's account.
            modelBuilder.Entity<PredictionRecord>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(prediction => prediction.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Each saved comparison belongs to the signed-in user who created it.
            modelBuilder.Entity<SavedTeamComparison>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(comparison => comparison.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Saved comparisons refer to two distinct official teams.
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

            // A scouting note belongs to an official team.
            modelBuilder.Entity<TeamScoutingNote>()
                .HasOne(note => note.Team)
                .WithMany()
                .HasForeignKey(note => note.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            // A scouting note is private to the signed-in user who created it.
            modelBuilder.Entity<TeamScoutingNote>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(note => note.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}