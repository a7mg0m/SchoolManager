using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    public interface ITeacherDocumentRepository : IRepository<TeacherDocument>
    {
        /// <summary>The teacher's documents (tracked, so they can be replaced or removed)</summary>
        Task<List<TeacherDocument>> GetByTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default);
    }
}
