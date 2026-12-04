using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>A student's name and where they study (for other services: exam committees)</summary>
    public record StudentLookupDto(
        Guid Id, string FullNameAr, string FullNameEn, Guid StageId, Guid GradeId, Guid? SectionId, Guid AcademicYearId, bool IsActive);

    /// <summary>The given students (unknown ids are left out)</summary>
    public record GetStudentLookupQuery(IReadOnlyCollection<Guid> Ids) : IQuery<List<StudentLookupDto>>;

    /// <summary>The active students of a grade in an academic year</summary>
    public record GetGradeStudentsQuery(Guid AcademicYearId, Guid GradeId) : IQuery<List<StudentLookupDto>>;

    public class StudentLookupQueryHandlers(IStudentRepository students)
        : IQueryHandler<GetStudentLookupQuery, List<StudentLookupDto>>, IQueryHandler<GetGradeStudentsQuery, List<StudentLookupDto>>
    {
        public async Task<List<StudentLookupDto>> Handle(GetStudentLookupQuery query, CancellationToken cancellationToken)
        {
            var ids = query.Ids.Where(id => id != Guid.Empty).Distinct().ToList();
            return ids.Count == 0 ? new() : (await students.GetLookupAsync(s => ids.Contains(s.Id), cancellationToken)).Select(ToDto).ToList();
        }

        public async Task<List<StudentLookupDto>> Handle(GetGradeStudentsQuery query, CancellationToken cancellationToken)
            => (await students.GetLookupAsync(
                    s => s.AcademicYearId == query.AcademicYearId && s.GradeId == query.GradeId && s.IsActive, cancellationToken))
                .Select(ToDto).ToList();

        private static StudentLookupDto ToDto(Student s) =>
            new(s.Id, s.FullName.Arabic, s.FullName.English, s.StageId, s.GradeId, s.SectionId, s.AcademicYearId, s.IsActive);
    }
}
