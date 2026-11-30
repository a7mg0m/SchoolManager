namespace SchoolManager.Management.Application
{
    /// <summary>
    /// Files that must never be served publicly (ID documents): kept outside wwwroot and read only
    /// through an endpoint that checks who is asking.
    /// </summary>
    public interface IPrivateFileStorage
    {
        /// <summary>Saves the file under a new name and returns that name</summary>
        Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default);

        /// <summary>Opens a saved file; null when it does not exist</summary>
        Stream? OpenRead(string storedName);

        void Delete(string storedName);
    }
}
