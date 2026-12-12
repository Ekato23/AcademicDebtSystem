namespace AcademicDebtAPI.Models
{
    public class TeachingAssignment
    {
        public long Id { get; set; }

        public long TeacherId { get; set; }

        public long SubjectId { get; set; }

        public long GroupId { get; set; }

        public int SemesterNumber { get; set; }

        public Teacher? Teacher { get; set; }

        public Subject? Subject { get; set; }
    }
}