using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Models;

namespace SmartMessManagement.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Meal> Meals { get; set; }
        public DbSet<MealBooking> MealBookings { get; set; }
        public DbSet<FoodWaste> FoodWaste { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<MealAttendance> MealAttendances { get; set; }
        public DbSet<PortionPreference> PortionPreferences { get; set; }
        public DbSet<MealRating> MealRatings { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unique: one attendance record per user per meal
            modelBuilder.Entity<MealAttendance>()
                .HasIndex(a => new { a.UserID, a.MealID })
                .IsUnique();

            // Unique: one portion preference per user per meal
            modelBuilder.Entity<PortionPreference>()
                .HasIndex(p => new { p.UserID, p.MealID })
                .IsUnique();

            // Unique: one rating per user per menu item per meal
            modelBuilder.Entity<MealRating>()
                .HasIndex(r => new { r.UserID, r.MenuItemID, r.MealID })
                .IsUnique();

            // Restrict cascade delete on FoodWaste -> User
            modelBuilder.Entity<FoodWaste>()
                .HasOne(f => f.RecordedByUser)
                .WithMany()
                .HasForeignKey(f => f.RecordedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on MealBooking -> User
            modelBuilder.Entity<MealBooking>()
                .HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on MealAttendance -> User
            modelBuilder.Entity<MealAttendance>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on PortionPreference -> User
            modelBuilder.Entity<PortionPreference>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on MealRating -> User
            modelBuilder.Entity<MealRating>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on MealRating -> MenuItem
            modelBuilder.Entity<MealRating>()
                .HasOne(r => r.MenuItem)
                .WithMany()
                .HasForeignKey(r => r.MenuItemID)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on Feedback -> User
            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict cascade delete on Notification -> User
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
