using System.Text.Json.Serialization;

namespace AcademicDebtWPF.Api;

public sealed class DebtRecord
{
    public long Id { get; set; }
    public long StudentId { get; set; }
    public long TeacherId { get; set; }
    public long SubjectId { get; set; }
    public long GroupId { get; set; }
    public int AttestationType { get; set; }
    public int Semester { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateOnly Deadline { get; set; }
    public DateTime? ClosedAt { get; set; }
}

public sealed class StudentRecord
{
    public long Id { get; set; }
    public string FullName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string? GroupName { get; set; }
    public long? GroupId { get; set; }
    public bool IsStudent { get; set; } = true;
    public string DisplayName => !string.IsNullOrWhiteSpace(FullName) ? FullName : $"{LastName} {FirstName} {MiddleName}".Trim();
}

public sealed class GroupRecord { public long Id { get; set; } public string Name { get; set; } = ""; }
public sealed class AssignmentRecord { public long Id { get; set; } public long TeacherId { get; set; } public long SubjectId { get; set; } public long GroupId { get; set; } }
public sealed class SubjectRecord
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string DisplayName => string.IsNullOrWhiteSpace(Code) ? Name : $"{Name} · {Code}";
}
public sealed class TeacherRecord { public long Id { get; set; } public string FirstName { get; set; } = ""; public string LastName { get; set; } = ""; public string? MiddleName { get; set; } public string DisplayName => $"{LastName} {FirstName} {MiddleName}".Trim(); }

public sealed class RetakeRecord
{
    public long Id { get; set; }
    public long DebtId { get; set; }
    public int AttemptNumber { get; set; }
    public long? OrderId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string Room { get; set; } = "";
    public string? Commission { get; set; }
    public int Result { get; set; }
    public string? Grade { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Comment { get; set; }
}

public sealed class ConsultationRecord
{
    public long Id { get; set; }
    public long SubjectId { get; set; }
    public long TeacherId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int Capacity { get; set; }
    public string Room { get; set; } = "";
    public int BookedPlaces { get; set; }
    public int FreePlaces { get; set; }
}

public sealed class OrderRecord { public long Id { get; set; } public string Number { get; set; } = ""; public long CreatedBy { get; set; } public DateTime CreatedAt { get; set; } public string? FilePath { get; set; } }
public sealed class ReferralRecord { public int Id { get; set; } public long AttemptId { get; set; } public string Number { get; set; } = ""; public long CreatedBy { get; set; } public DateTime CreatedAt { get; set; } public string? FilePath { get; set; } }

public sealed class ApiViewRow
{
    public long Id { get; set; }
    public string First { get; set; } = "";
    public string Second { get; set; } = "";
    public string Third { get; set; } = "";
    public string Fourth { get; set; } = "";
    public string Fifth { get; set; } = "";
    public string Sixth { get; set; } = "";
}
