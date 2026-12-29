
using Common.Models;
using Common.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Globalization;
using Regex = System.Text.RegularExpressions.Regex;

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            MapTable(modelBuilder.Entity<Debt>(), "debts");
            MapTable(modelBuilder.Entity<Consultation>(), "consultations");
            MapTable(modelBuilder.Entity<ConsultationBooking>(), "consultationbookings");
            MapTable(modelBuilder.Entity<RetakeAttempt>(), "retakeattempts");
            MapTable(modelBuilder.Entity<Order>(), "orders");
            modelBuilder.Entity<Referral>().Ignore(r => r.Teacher);
            MapTable(modelBuilder.Entity<Referral>(), "referrals");
            MapTable(modelBuilder.Entity<User>(), "users");
            MapTable(modelBuilder.Entity<Applicant>(), "applicants");
            MapTable(modelBuilder.Entity<Group>(), "groups");
            MapTable(modelBuilder.Entity<Teacher>(), "teachers");
            MapTable(modelBuilder.Entity<Subject>(), "subjects");
            modelBuilder.Entity<User>().Property(x => x.Id).ValueGeneratedNever();
            modelBuilder.Entity<Applicant>().Property(x => x.Id).ValueGeneratedNever();
            modelBuilder.Entity<Group>().Property(x => x.Id).ValueGeneratedNever();
            modelBuilder.Entity<Teacher>().Property(x => x.Id).ValueGeneratedNever();
            modelBuilder.Entity<Subject>().Property(x => x.Id).ValueGeneratedNever();
            modelBuilder.Entity<Applicant>().Ignore(x => x.Email);
            modelBuilder.Entity<Subject>().Ignore(x => x.Description);
            modelBuilder.Entity<Subject>().Ignore(x => x.AssessmentCriteria);

            modelBuilder.Entity<Debt>().Property(d => d.AttestationType)
                .HasColumnName("attestation_type_id")
                .HasConversion(value => (int)value + 1, value => (AttestationType)(value - 1));
            modelBuilder.Entity<Debt>().Property(d => d.Semester)
                .HasConversion(value => ((int)value).ToString(CultureInfo.InvariantCulture),
                    value => (Semester)int.Parse(value, CultureInfo.InvariantCulture));
            modelBuilder.Entity<Debt>().Property(d => d.Status)
                .HasConversion(value => StatusToDatabase(value), value => StatusFromDatabase(value));
            modelBuilder.Entity<RetakeAttempt>().Property(r => r.Result)
                .HasConversion(value => value.ToString().ToLowerInvariant(),
                    value => Enum.Parse<RetakeResult>(value, true));
            modelBuilder.Entity<RetakeAttempt>().HasOne(r => r.Order).WithMany()
                .HasForeignKey(r => r.OrderId);
            modelBuilder.Entity<Referral>().HasOne(r => r.Attempt).WithMany()
                .HasForeignKey(r => r.AttemptId);
        }

        private static void MapTable<TEntity>(EntityTypeBuilder<TEntity> entity, string table) where TEntity : class
        {
            entity.ToTable(table);
            foreach (var property in entity.Metadata.GetProperties())
                property.SetColumnName(Regex.Replace(property.Name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant());
        }

        private static string StatusToDatabase(DebtStatus value) => value switch
        {
            DebtStatus.Open => "open",
            DebtStatus.InProgress => "in_progress",
            DebtStatus.Closed => "closed",
            DebtStatus.NotLiquidated => "not_liquidated",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };

        private static DebtStatus StatusFromDatabase(string value) => value switch
        {
            "open" => DebtStatus.Open,
            "in_progress" => DebtStatus.InProgress,
            "closed" => DebtStatus.Closed,
            "not_liquidated" => DebtStatus.NotLiquidated,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Неизвестный статус задолженности")
        };
        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string connectionString =
                    "Server=localhost;Port=3306;Database=retakeflow;User=root;Password=;";

                optionsBuilder.UseMySql(
                    connectionString,
                    ServerVersion.AutoDetect(connectionString)
                );
            }
        }
    }
}
