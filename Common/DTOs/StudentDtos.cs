namespace Common.DTOs;

public class AdmissionsTokenResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class ExternalStudentDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsStudent { get; set; }
    public bool LivesInDormitory { get; set; }
    public int? GroupId { get; set; }
    public string? GroupName { get; set; }
}

public class StudentGroupDto
{
    public int StudentId { get; set; }
    public int GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public string SubjectCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public int AdmissionYear { get; set; }
    public int Course { get; set; }
}
