using AcademicDebtWPF.Api;

namespace AcademicDebtWPF.Dialogs;

public sealed class DebtSelection(
    IReadOnlyList<StudentRecord> students, IReadOnlyList<SubjectRecord> subjects,
    IReadOnlyList<TeacherRecord> teachers, IReadOnlyList<AssignmentRecord> assignments,
    long? currentTeacherId)
{
    public List<StudentRecord> Students() => students
        .Where(s => s.IsStudent && s.GroupId is > 0 && (currentTeacherId == null ||
            assignments.Any(a => a.GroupId == s.GroupId && a.TeacherId == currentTeacherId)))
        .DistinctBy(s => s.Id).OrderBy(s => s.DisplayName).ToList();

    public List<SubjectRecord> Subjects(long? groupId)
    {
        var ids = assignments.Where(a => a.GroupId == groupId &&
            (currentTeacherId == null || a.TeacherId == currentTeacherId)).Select(a => a.SubjectId).ToHashSet();
        return subjects.Where(s => ids.Contains(s.Id)).DistinctBy(s => s.Id).OrderBy(s => s.Name).ToList();
    }

    public List<TeacherRecord> Teachers(long? groupId, long? subjectId)
    {
        var ids = assignments.Where(a => a.GroupId == groupId && a.SubjectId == subjectId &&
            (currentTeacherId == null || a.TeacherId == currentTeacherId)).Select(a => a.TeacherId).ToHashSet();
        return teachers.Where(t => ids.Contains(t.Id)).DistinctBy(t => t.Id).OrderBy(t => t.DisplayName).ToList();
    }

    public bool IsValid(StudentRecord student, SubjectRecord subject, TeacherRecord teacher) =>
        Students().Any(s => s.Id == student.Id && s.GroupId == student.GroupId) &&
        Subjects(student.GroupId).Any(s => s.Id == subject.Id) &&
        Teachers(student.GroupId, subject.Id).Any(t => t.Id == teacher.Id);
}
