namespace SchoolManager.Management.Application
{
    /// <summary>Another request changed the same data at the same time: nothing was saved, try again</summary>
    public class SaveConflictException(Exception inner) : Exception("SaveConflict", inner);

    /// <summary>
    /// Runs work (reading, checking and saving) in one serializable transaction, so what was checked is still true
    /// when it is saved. For example, a duplicate insurance number is found by the check and never reaches the unique
    /// index, whose SQL Server error (which EF Core logs) contains the number.
    /// Read the data inside the work, not before it.
    /// </summary>
    public interface IExclusiveTransaction
    {
        Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default);
    }
}
