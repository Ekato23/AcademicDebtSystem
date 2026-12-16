using Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;
using Common.Enums;

namespace Common.Models
{
    public class Debt
    {
        public long Id { get; set; }
        public long StudentId { get; set; }
        public long TeacherId { get; set; }
        public long SubjectId { get; set; }
        public long GroupId { get; set; }
        public AttestationType AttestationType { get; set; }
        public Semester Semester { get; set; }
        public DebtStatus Status { get; set; } = DebtStatus.Open;
        public DateTime CreatedAt { get; set; }
        public DateOnly Deadline { get; set; }
        public DateTime? ClosedAt { get; set; }
    }
}
