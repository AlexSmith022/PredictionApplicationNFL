using Microsoft.EntityFrameworkCore;
using NFLPredictions.Models;

namespace NFLPredictions.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Team> Teams { get; set; }
        public DbSet<NflGame> Games { get; set; }
        public DbSet<PredictionRecord> PredictionRecords { get; set; }
        public DbSet<SavedTeamComparison> SavedTeamComparisons { get; set; }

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