using SchoolManager.Management.Application;

namespace SchoolManager.Management.API.Services
{
    /// <summary>
    /// Keeps files in App_Data/documents (outside wwwroot, so UseStaticFiles never serves them).
    /// File names are new GUIDs; the uploaded name is never used.
    /// </summary>
    public class PrivateFileStorage : IPrivateFileStorage
    {
        private readonly string _root;
        private readonly ILogger<PrivateFileStorage> _logger;

        public PrivateFileStorage(IWebHostEnvironment environment, ILogger<PrivateFileStorage> logger)
        {
            _root = Path.Combine(environment.ContentRootPath, "App_Data", "documents");
            _logger = logger;
        }

        public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(_root);
            var name = $"{Guid.NewGuid():N}{extension}";
            var path = Path.Combine(_root, name);
            try
            {
                await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await content.CopyToAsync(file, cancellationToken);
            }
            catch
            {
                // Upload interrupted: no half-written document stays behind
                Delete(name);
                throw;
            }
            return name;
        }

        public Stream? OpenRead(string storedName)
        {
            var path = ToPath(storedName);
            if (!File.Exists(path))
            {
                _logger.LogWarning("Document file {Name} is missing", storedName);
                return null;
            }
            // FileShare.Delete: the document can be replaced while someone is reading it
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, useAsync: true);
        }

        public void Delete(string storedName)
        {
            try
            {
                File.Delete(ToPath(storedName));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Could not delete document file {Name}", storedName);
            }
        }

        /// <summary>Only the file name part is used, so the path always stays in the folder</summary>
        private string ToPath(string storedName) => Path.Combine(_root, Path.GetFileName(storedName));
    }
}
