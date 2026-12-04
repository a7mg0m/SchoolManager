using BuildingBlocks;

namespace SchoolManager.Attendance.Domain
{
    public interface ITripRepository : IRepository<Trip>
    {
        /// <summary>The status of each trip on a date (no students loaded)</summary>
        Task<List<TripStatus>> GetStatusesOnAsync(DateOnly date, CancellationToken cancellationToken = default);
    }
}
