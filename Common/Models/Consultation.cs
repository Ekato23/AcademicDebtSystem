using System;
using System.Collections.Generic;
using System.Text;

namespace Common.Models
{
    public class Consultation
    {
        public long Id { get; set; }
        public long SubjectId { get; set; }
        public long TeacherId { get; set; }
        public DateOnly Date { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public int Capacity { get; set; }
        public string Room { get; set; } = string.Empty;
    }
}
