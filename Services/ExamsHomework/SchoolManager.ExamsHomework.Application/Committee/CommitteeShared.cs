using System.Globalization;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    public class CommitteeStudentDto
    {
        public Guid StudentId { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public Guid GradeId { get; set; }
        public int? SeatNumber { get; set; }
    }

    public class ProctorAssignmentDto
    {
        public Guid Id { get; set; }
        public Guid ExamId { get; set; }
        public Guid CommitteeId { get; set; }
        public int CommitteeNumber { get; set; }
        public ProctorType ProctorType { get; set; }
        public Guid ProctorId { get; set; }
        public string ProctorName { get; set; } = string.Empty;
        public ProctorRole Role { get; set; }

        public static ProctorAssignmentDto From(ExamCommitteeProctor p) => new()
        {
            Id = p.Id,
            ExamId = p.ExamId,
            CommitteeId = p.CommitteeId,
            CommitteeNumber = p.Committee?.CommitteeNumber ?? 0,
            ProctorType = p.ProctorType,
            ProctorId = p.ProctorId,
            ProctorName = p.ProctorName,
            Role = p.Role
        };
    }

    public static class CommitteeRules
    {
        /// <summary>Arabic name order, then English, then id</summary>
        public static readonly StringComparer NameOrder = StringComparer.Create(new CultureInfo("ar-EG"), CompareOptions.IgnoreCase);

        /// <summary>
        /// The committee students who sit this exam: of its grade; for a second final, only those who failed its Final
        /// </summary>
        public static async Task<List<CommitteeStudent>> SittingAsync(Exam exam, IEnumerable<CommitteeStudent> rows, IExamRepository exams, CancellationToken cancellationToken)
        {
            var sitting = rows.Where(r => r.GradeId == exam.GradeId).ToList();
            if (exam.ExamType != ExamType.SecondFinal) return sitting;

            var original = exam.OriginalExamId is Guid id ? await exams.GetWithResultsAsync(id, cancellationToken) : null;
            var failed = original is null ? new HashSet<Guid>() : SecondFinal.FailedStudents(original).Keys.ToHashSet();
            return sitting.Where(r => failed.Contains(r.StudentId)).ToList();
        }
    }
}
