using BuildingBlocks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using SchoolManager.Management.Application;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.API.Controllers
{
    /// <summary>
    /// Family documents: the parent's national ID, each student's birth certificate and personal image.
    /// School staff manage them. A parent only sees their own ID and their own children's documents
    /// (the parent id comes from the token). Nobody else may see them.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/family-document")]
    public class FamilyDocumentsController : PrivateDocumentsController
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public FamilyDocumentsController(IMediator mediator, ICurrentUserService currentUser, IDataProtectionProvider protection)
            : base(protection, "FamilyDocuments.Link.v1")
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        /// <summary>Parent app: the logged-in parent's ID and their children's documents</summary>
        [HttpGet("my")]
        public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
        {
            if (_currentUser.ParentId is not Guid parentId)
                return Forbidden("NotAParent");

            var documents = await _mediator.Send(new GetFamilyDocumentsQuery(parentId, ActiveOnly: true), cancellationToken);
            // A student's own login: their own documents only
            if (_currentUser.StudentId is Guid me)
                documents = documents.Where(d => d.OwnerId == me).ToList();
            return Ok(new ApiResponse { data = documents });
        }

        /// <summary>Staff: the documents of a parent and all their students</summary>
        [HttpGet("parent/{parentId:guid}")]
        public async Task<IActionResult> GetByParent(Guid parentId, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsStaff) return Forbidden("StaffOnly");

            return Ok(new ApiResponse { data = await _mediator.Send(new GetFamilyDocumentsQuery(parentId, ActiveOnly: false), cancellationToken) });
        }

        /// <summary>Staff: adds or replaces a document (form: ownerId, type, file)</summary>
        [HttpPost("upload")]
        [RequestSizeLimit(FamilyDocumentRules.MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = FamilyDocumentRules.MaxRequestBytes)]
        public async Task<IActionResult> Upload(
            [FromForm] Guid ownerId, [FromForm] FamilyDocumentType type, IFormFile? file, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsStaff) return Forbidden("StaffOnly");
            if (file is null) return BadRequest(new ApiResponse(400, "FileRequired"));

            try
            {
                await using var stream = file.OpenReadStream();
                var saved = await _mediator.Send(new SaveFamilyDocumentCommand(ownerId, type, file.Length, stream), cancellationToken);
                return Ok(new ApiResponse { message = "Uploaded Successfully", data = saved });
            }
            catch (FamilyDocumentException ex)
            {
                return BadRequest(new ApiResponse(400, ex.ErrorKey));
            }
        }

        /// <summary>Staff: deletes a document and its file</summary>
        [HttpDelete("delete/{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsStaff) return Forbidden("StaffOnly");

            return await _mediator.Send(new DeleteFamilyDocumentCommand(id), cancellationToken)
                ? Ok(new ApiResponse { message = "Deleted Successfully" })
                : DocumentNotFound();
        }

        /// <summary>The file, for staff or the parent it belongs to</summary>
        [HttpGet("{id:guid}/file")]
        public async Task<IActionResult> GetFile(Guid id, CancellationToken cancellationToken)
            => await CanSeeAsync(id, cancellationToken) ? await SendFileAsync(id, cancellationToken) : DocumentNotFound();

        /// <summary>
        /// A link to the file that works for two minutes without a login, so the parent app can open a PDF in the
        /// phone's browser (which cannot send the app's token). Same access check as the file.
        /// </summary>
        [HttpPost("{id:guid}/link")]
        public async Task<IActionResult> CreateLink(Guid id, CancellationToken cancellationToken)
        {
            if (!await CanSeeAsync(id, cancellationToken)) return DocumentNotFound();

            return SendLink("api/family-document", id);
        }

        /// <summary>Opens a link made by {id}/link; the encrypted ticket says which document and until when</summary>
        [AllowAnonymous]
        [HttpGet("open")]
        public async Task<IActionResult> Open([FromQuery] string? ticket, CancellationToken cancellationToken)
            => ReadTicket(ticket) is Guid id ? await SendFileAsync(id, cancellationToken) : DocumentNotFound();

        private async Task<bool> CanSeeAsync(Guid documentId, CancellationToken cancellationToken)
        {
            if (_currentUser.IsStaff) return true;
            if (_currentUser.ParentId is not Guid parentId) return false;
            if (_currentUser.StudentId is Guid me)
                return (await _mediator.Send(new GetFamilyDocumentsQuery(parentId, ActiveOnly: true), cancellationToken))
                    .Any(d => d.Id == documentId && d.OwnerId == me);
            return await _mediator.Send(new CanParentSeeDocumentQuery(parentId, documentId), cancellationToken);
        }

        private async Task<IActionResult> SendFileAsync(Guid id, CancellationToken cancellationToken)
            => SendFile(await _mediator.Send(new OpenFamilyDocumentQuery(id), cancellationToken));
    }
}
