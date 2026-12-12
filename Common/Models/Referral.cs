namespace AcademicDebtAPI.Models
{
    public class Referral
    {
        public int Id { get; set; }

        public long AttemptId { get; set; }

        public string Number { get; set; } = null!;

        public long CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? FilePath { get; set; }

        public RetakeAttempt? Attempt { get; set; }

        public Teacher? Teacher { get; set; }
    }
}