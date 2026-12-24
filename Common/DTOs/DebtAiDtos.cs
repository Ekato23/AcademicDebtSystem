namespace Common.DTOs;

public record DebtAiContext(long DebtId, long SubjectId, string SubjectName,
    string TeacherComment, string SubjectDescription, string? AssessmentCriteria);

public record DebtAiAnalysis(DebtAiContext Context, string Analysis, DateTime GeneratedAt);
