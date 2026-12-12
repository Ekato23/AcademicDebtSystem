namespace AcademicDebtAPI.Models
{
    public class Teacher
    {
        public long Id { get; set; }

        public string LastName { get; set; } = null!;

        public string FirstName { get; set; } = null!;

        public string? MiddleName { get; set; }
    }
}