using Microsoft.EntityFrameworkCore;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class FamilyDocumentRepository : BaseRepository<FamilyDocument>, IFamilyDocumentRepository
    {
        public FamilyDocumentRepository(ManagementDbContext context) : base(context)
        {
        }

        public Task<List<FamilyDocument>> GetByOwnersAsync(IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken = default)
            => _dbSet.Where(x => ownerIds.Contains(x.OwnerId)).ToListAsync(cancellationToken);
    }
}
