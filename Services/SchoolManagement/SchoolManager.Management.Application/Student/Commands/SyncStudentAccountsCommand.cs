using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    /// <summary>
    /// Gives every student a User and UserProfile in the Identity service.
    /// A student without a login gets the National ID as login name and first password (like teachers);
    /// a student who already has one is re-sent (creates the profile if missing, updates the rest).
    /// Safe to run more than once.
    /// </summary>
    public record SyncStudentAccountsCommand() : ICommand<SyncStudentAccountsResult>;

    /// <param name="Created">Students given a new login (National ID)</param>
    /// <param name="Updated">Students that already had a login, re-sent</param>
    /// <param name="Skipped">Students with no National ID, or whose National ID is already used as a login</param>
    public record SyncStudentAccountsResult(int Created, int Updated, int Skipped);
}
