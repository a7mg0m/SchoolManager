using BuildingBlocks;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManager.Management.Domain
{
    public interface IStudentRepository : IRepository<Student>
    {
        /// <summary>
        /// Returns the subset of the given national IDs that already belong to a student.
        /// </summary>
        Task<List<string>> GetExistingNationalIdsAsync(IEnumerable<string> nationalIds, CancellationToken cancellationToken = default);

        /// <summary>
        /// Active students of a parent, with their Stage, Grade and Section loaded (read-only).
        /// </summary>
        Task<List<Student>> GetByParentWithAcademicInfoAsync(Guid parentId, CancellationToken cancellationToken = default);

        /// <summary>
        /// The given students with their Grade, Section and Parent loaded (read-only); unknown ids are skipped.
        /// </summary>
        Task<List<Student>> GetByIdsWithParentAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

        /// <summary>Students matching the filter, read-only, nothing else loaded (lookups for other services)</summary>
        Task<List<Student>> GetLookupAsync(System.Linq.Expressions.Expression<Func<Student, bool>> filter, CancellationToken cancellationToken = default);

        /// <summary>One student with their Stage, Grade and Section loaded (read-only); null when unknown.</summary>
        Task<Student?> GetByIdWithAcademicInfoAsync(Guid id, CancellationToken cancellationToken = default);
    }

}
