using Domain.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dll.Context
{
    public class AppDbContext : IdentityDbContext<User>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        //public DbSet<User> Users { get; set; }
        public DbSet<Movie> Movies { get; set; }
        public DbSet<MovieComment> MovieComments { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        public DbSet<UserSubscription> UserSubscriptions { get; set; }
        public DbSet<StripePaymentLog> StripePaymentLogs { get; set; }

        public DbSet<MovieSession> MovieSessions { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<User>()
                .HasMany(u => u.Movies)
                .WithOne(m => m.User)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Movie>(entity =>
            {
                entity.Property(m => m.ShortDescription)
                    .IsRequired()
                    .HasMaxLength(300)
                    .HasDefaultValue(string.Empty);
            });

            builder.Entity<RefreshToken>()
                .HasIndex(x => x.TokenHash)
                .IsUnique();

            builder.Entity<SubscriptionPlan>()
                .Property(p => p.Price)
                .HasPrecision(18, 2);

            builder.Entity<UserSubscription>()
                .HasIndex(s => s.UserId)
                .IsUnique();

            builder.Entity<StripePaymentLog>()
                .HasIndex(x => x.SessionId)
                .IsUnique();

            builder.Entity<MovieSession>(entity =>
            {
                entity.Property(s => s.HallName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(s => s.Price)
                    .HasPrecision(18, 2);

                entity.HasIndex(s => s.StartsAt);

                entity.HasOne(s => s.Movie)
                    .WithMany(m => m.Sessions)
                    .HasForeignKey(s => s.MovieId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
