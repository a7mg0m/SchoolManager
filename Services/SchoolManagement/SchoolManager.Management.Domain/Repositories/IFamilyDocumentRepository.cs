using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    public interface IFamilyDocumentRepository : IRepository<FamilyDocument>
    {
        /// <summary>The documents of these parents / students (tracked, so they can be removed)</summary>
        Task<List<FamilyDocument>> GetByOwnersAsync(IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken = default);
    }
}
