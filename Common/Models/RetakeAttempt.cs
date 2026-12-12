using Common.Enums;

namespace AcademicDebtAPI.Models
{
    public class RetakeAttempt
    {
        public long Id { get; set; }

        public long DebtId { get; set; }

        public int AttemptNumber { get; set; }

        public long? OrderId { get; set; }

        public DateTime ScheduledAt { get; set; }

        public string Room { get; set; } = null!;

        public string? Commission { get; set; }

        public RetakeResult Result { get; set; }
            = RetakeResult.Pending;

        public string? Grade { get; set; }

        public DateTime? CompletedAt { get; set; }

        public string? Comment { get; set; }

        public Order? Order { get; set; }
    }
}