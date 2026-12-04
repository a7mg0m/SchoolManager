using BuildingBlocks.CQRS;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    public class GetChildExamsQueryHandler(IExamRepository repository) : IQueryHandler<GetChildExamsQuery, List<ChildExamDto>>
    {
        public async Task<List<ChildExamDto>> Handle(GetChildExamsQuery query, CancellationToken cancellationToken)
        {
            var child = query.Child;
            var exams = await repository.GetForStudentAsync(
                child.AcademicYearId, child.GradeId, child.SectionId ?? Guid.Empty, child.Id, cancellationToken);

            // Parents (not teachers) see Midterm / Final results only once approved
            var forFamily = !query.AnswerModelAlways;
            bool Hidden(Exam e) => forFamily && !e.IsResultVisibleToFamily;

            // A second final is for the child only when they failed its Final (parents: only once that Final is approved)
            bool Concerns(Exam e)
            {
                if (e.ExamType != ExamType.SecondFinal) return true;
                var original = exams.FirstOrDefault(x => x.Id == e.OriginalExamId);
                if (original is null || Hidden(original)) return false;
                var result = original?.ExamResults.FirstOrDefault(r => r.StudentId == child.Id);
                return original is not null && result is not null && !original.IsPassed(result.Score);
            }

            return exams
                .Where(Concerns)
                // Only the semester chosen in the app (all semesters when none is chosen)
                .Where(e => query.SemesterId is not Guid semester || e.SemesterId == semester)
                .OrderBy(e => e.ExamDate).ThenBy(e => e.StartTime)
                .Select(e =>
                {
                    var result = Hidden(e) ? null : e.ExamResults.FirstOrDefault(r => r.StudentId == child.Id);
                    query.SubjectNames.TryGetValue(e.SubjectId, out var subject);
                    return new ChildExamDto
                    {
                        Id = e.Id,
                        ExamType = e.ExamType,
                        Month = e.Month,
                        SubjectId = e.SubjectId,
                        SubjectNameAr = subject.Ar ?? string.Empty,
                        SubjectNameEn = subject.En ?? string.Empty,
                        ExamDate = e.ExamDate,
                        StartTime = e.StartTime,
                        EndTime = e.EndTime,
                        Duration = e.Duration,
                        Weight = e.Weight,
                        SuccessScore = e.SuccessScore,
                        ResultPending = e.NeedsResultApproval && !e.IsResultApproved,
                        // A parent sees the answer model once the child's result is out
                        AnswerModelUrl = query.AnswerModelAlways || result is not null ? e.AnswerModelUrl : null,
                        Score = result?.Score,
                        IsPassed = result is null ? null : e.IsPassed(result.Score),
                        Percentage = result is null || e.Weight <= 0
                            ? null
                            : Math.Round(Math.Clamp(result.Score / e.Weight * 100, 0, 100), 1)
                    };
                })
                .ToList();
        }
    }
}
