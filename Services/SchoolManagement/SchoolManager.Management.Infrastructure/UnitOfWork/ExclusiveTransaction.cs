using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolManager.Management.Application;

namespace SchoolManager.Management.Infrastructure
{
    public class ExclusiveTransaction(ManagementDbContext context) : IExclusiveTransaction
    {
        private const int Deadlock = 1205;
        private const int DuplicateIndexKey = 2601;
        private const int DuplicateConstraintKey = 2627;

        public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
                var result = await work();
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception ex) when (IsConflict(ex))
            {
                throw new SaveConflictException(ex);
            }
        }

        private static bool IsConflict(Exception? ex) =>
            ex is not null && (ex is DbUpdateConcurrencyException
                || ex is SqlException { Number: Deadlock or DuplicateIndexKey or DuplicateConstraintKey }
                || IsConflict(ex.InnerException));
    }
}
