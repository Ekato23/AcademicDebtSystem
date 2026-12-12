namespace AcademicDebtAPI.Models
{
    public class Subject
    {
        public long Id { get; set; }

        public string Name { get; set; } = null!;

        public string Code { get; set; } = null!;

        public string? Description { get; set; }

        public string? AssessmentCriteria { get; set; }

    }
}