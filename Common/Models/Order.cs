namespace AcademicDebtAPI.Models
{
    public class Order
    {
        public long Id { get; set; }

        public string Number { get; set; } = null!;

        public long CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? FilePath { get; set; }
    }
}