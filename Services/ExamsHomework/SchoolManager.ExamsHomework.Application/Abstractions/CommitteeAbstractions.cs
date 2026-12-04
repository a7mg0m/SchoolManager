namespace SchoolManager.ExamsHomework.Application
{
    /// <summary>A student's name and where they study (Management service)</summary>
    public sealed record StudentInfo(Guid Id, string NameAr, string NameEn, Guid StageId, Guid GradeId, Guid? SectionId, Guid AcademicYearId, bool IsActive);

    /// <summary>A teacher or an employee who can be a proctor; IsAvailable: active (and, for a teacher, in service)</summary>
    public sealed record PersonOption(Guid Id, string NameAr, string NameEn, bool IsAvailable)
    {
        public string Name => string.IsNullOrWhiteSpace(NameAr) ? NameEn : NameAr;
    }

    /// <summary>Employees from the Identity service</summary>
    public interface IIdentityClient
    {
        /// <summary>Every employee; null when the Identity service could not answer</summary>
        Task<IReadOnlyList<PersonOption>?> GetEmployeesAsync(string authorization, CancellationToken cancellationToken = default);
    }
}
