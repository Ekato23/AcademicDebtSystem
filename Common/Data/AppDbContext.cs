
using Common.Models;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // Наши таблицы
        public DbSet<Debt> Debts { get; set; }
        public DbSet<Consultation> Consultations { get; set; }
        public DbSet<ConsultationBooking> ConsultationBookings { get; set; }
        public DbSet<RetakeAttempt> RetakeAttempts { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Referral> Referrals { get; set; }

        // Интегрируемые таблицы
        public DbSet<User> Users { get; set; }
        public DbSet<Applicant> Applicants { get; set; }
        public DbSet<Group> Groups { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<TeachingAssignment> TeachingAssignments { get; set; }
        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string connectionString =
                    "Server=localhost;Port=3306;Database=retakeflow;User=root;Password=12345;";

                optionsBuilder.UseMySql(
                    connectionString,
                    ServerVersion.AutoDetect(connectionString)
                );
            }
        }
    }
}
