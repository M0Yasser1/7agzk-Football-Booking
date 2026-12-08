using Microsoft.EntityFrameworkCore;
using Project_MVC.Models;

namespace Project_MVC.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Field> Fields => Set<Field>();
        public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<Coach> Coaches => Set<Coach>();
        public DbSet<TrainingSession> TrainingSessions => Set<TrainingSession>();
        public DbSet<TrainingBooking> TrainingBookings => Set<TrainingBooking>();
        public DbSet<PaymentTraining> PaymentTrainings => Set<PaymentTraining>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(e =>
            {
                e.Property(u => u.Name).HasMaxLength(100).IsRequired();
                e.Property(u => u.Email).HasMaxLength(150).IsRequired();
                e.Property(u => u.Phone).HasMaxLength(20).IsRequired();
                e.Property(u => u.Role).HasMaxLength(20).IsRequired();
                e.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
                e.HasIndex(u => u.Email).IsUnique();
            });

            modelBuilder.Entity<Field>(e =>
            {
                e.Property(f => f.Type).HasMaxLength(20).IsRequired();
                e.Property(f => f.Name).HasMaxLength(100).IsRequired();
                e.Property(f => f.Description).HasMaxLength(1000).IsRequired();
                e.Property(f => f.Status).HasMaxLength(20).IsRequired();
                e.Property(f => f.FieldImage).HasMaxLength(300);
            });

            modelBuilder.Entity<Coach>(e =>
            {
                e.Property(c => c.FullName).HasMaxLength(100).IsRequired();
                e.Property(c => c.Email).HasMaxLength(150).IsRequired();
                e.Property(c => c.Phone).HasMaxLength(20).IsRequired();
                e.Property(c => c.Experience).HasMaxLength(1000).IsRequired();
                e.Property(c => c.CoachImage).HasMaxLength(300);
            });

            modelBuilder.Entity<TimeSlot>(e =>
            {
                e.Property(t => t.Status).HasMaxLength(20).IsRequired();
                // One field cannot have two slots that start at the same time on the same day.
                e.HasIndex(t => new { t.FieldId, t.Date, t.StartTime }).IsUnique();

                e.HasOne(t => t.field)
                 .WithMany(f => f.timeSlots)
                 .HasForeignKey(t => t.FieldId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(t => t.booking)
                 .WithMany(b => b.timeslots)
                 .HasForeignKey(t => t.BookingId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Booking>(e =>
            {
                e.Property(b => b.Status).HasMaxLength(20).IsRequired();
                e.HasIndex(b => new { b.Status, b.CreatedAt });

                e.HasOne(b => b.user)
                 .WithMany(u => u.bookings)
                 .HasForeignKey(b => b.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.payment)
                 .WithOne(p => p.booking)
                 .HasForeignKey<Payment>(p => p.BookingId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Payment>(e =>
            {
                e.Property(p => p.Status).HasMaxLength(20).IsRequired();
                e.Property(p => p.Method).HasMaxLength(50).IsRequired();
                e.Property(p => p.TransactionRef).HasMaxLength(50).IsRequired();
                e.HasIndex(p => p.TransactionRef).IsUnique();
            });

            modelBuilder.Entity<TrainingSession>(e =>
            {
                e.HasOne(s => s.field)
                 .WithMany(f => f.trainingsessions)
                 .HasForeignKey(s => s.FieldId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(s => s.Coach)
                 .WithMany(c => c.trainingsessions)
                 .HasForeignKey(s => s.CoachId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TrainingBooking>(e =>
            {
                e.Property(b => b.Status).HasMaxLength(20).IsRequired();

                e.HasOne(b => b.user)
                 .WithMany(u => u.trainingbookings)
                 .HasForeignKey(b => b.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.trainingSession)
                 .WithMany(s => s.trainingBookings)
                 .HasForeignKey(b => b.TrainingSessionId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.paymentTraining)
                 .WithOne(p => p.trainingBooking)
                 .HasForeignKey<PaymentTraining>(p => p.TrainingBookingId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PaymentTraining>(e =>
            {
                e.Property(p => p.Status).HasMaxLength(20).IsRequired();
                e.Property(p => p.Method).HasMaxLength(50).IsRequired();
                e.Property(p => p.TransactionRef).HasMaxLength(50).IsRequired();
                e.HasIndex(p => p.TransactionRef).IsUnique();
            });
        }
    }
}
