namespace BuildingBlocks
{
    /// <summary>What an employee group may do on a page (the same flags as the admin site's appCan)</summary>
    public enum PermissionAction
    {
        /// <summary>No action (RequirePermissionAttribute.OrAction not set)</summary>
        None = -1,
        View,
        Add,
        Edit,
        Delete
    }

    public enum PermissionResult
    {
        Allowed,
        Denied,
        /// <summary>The login was not accepted</summary>
        NotSignedIn,
        /// <summary>The permissions could not be read: the request must be refused</summary>
        Unavailable
    }

    /// <summary>Reads the permissions of the user who sent the request (used by <see cref="RequirePermissionAttribute"/>)</summary>
    public interface IPermissionChecker
    {
        /// <param name="authorization">The request's Authorization header</param>
        /// <param name="routes">Menu routes; the action on any one of them is enough</param>
        Task<PermissionResult> CheckAsync(
            string authorization, PermissionAction action, IReadOnlyCollection<string> routes, CancellationToken cancellationToken = default);
    }
}
