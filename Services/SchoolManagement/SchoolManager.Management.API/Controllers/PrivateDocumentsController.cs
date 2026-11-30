using System.Security.Cryptography;
using BuildingBlocks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using SchoolManager.Management.Application;

namespace SchoolManager.Management.API.Controllers
{
    /// <summary>
    /// What the controllers of private documents share: sending a file so that nothing keeps a copy, and links that
    /// open a file without a login for two minutes (phone browsers cannot send the app's token).
    /// Each controller has its own link purpose, so a link of one never opens a document of another.
    /// </summary>
    public abstract class PrivateDocumentsController : ControllerBase
    {
        private static readonly TimeSpan LinkLifetime = TimeSpan.FromMinutes(2);

        private readonly ITimeLimitedDataProtector _links;

        protected PrivateDocumentsController(IDataProtectionProvider protection, string linkPurpose)
        {
            _links = protection.CreateProtector(linkPurpose).ToTimeLimitedDataProtector();
        }

        /// <summary>Check access before calling: whoever has the link can open the document</summary>
        protected IActionResult SendLink(string route, Guid documentId)
        {
            NoStore();
            var ticket = _links.Protect(documentId.ToString("N"), LinkLifetime);
            return Ok(new ApiResponse { data = $"/{route}/open?ticket={Uri.EscapeDataString(ticket)}" });
        }

        /// <summary>The document a link is for; null when the link is wrong, changed or expired</summary>
        protected Guid? ReadTicket(string? ticket)
        {
            try
            {
                return Guid.ParseExact(_links.Unprotect(ticket ?? string.Empty), "N");
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException)
            {
                return null;
            }
        }

        protected IActionResult SendFile(FamilyDocumentFile? file)
        {
            if (file is null) return DocumentNotFound();

            NoStore();
            Response.Headers.XContentTypeOptions = "nosniff";
            Response.Headers["Referrer-Policy"] = "no-referrer";
            return File(file.Content, file.ContentType);
        }

        /// <summary>Browsers and proxies must not keep copies of these documents</summary>
        private void NoStore() => Response.Headers.CacheControl = "no-store, private";

        /// <summary>Also the answer when the document belongs to someone else, so ids cannot be probed</summary>
        protected NotFoundObjectResult DocumentNotFound() => NotFound(new ApiResponse(404, "DocumentNotFound"));

        protected ObjectResult Forbidden(string key) => StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, key));
    }
}
