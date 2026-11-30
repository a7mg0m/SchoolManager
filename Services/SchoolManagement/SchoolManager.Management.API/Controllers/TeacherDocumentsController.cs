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
    /// Teachers' national IDs and certificates. School staff manage them; a teacher in service only sees their own
    /// (the teacher id comes from the token). Nobody else may see them.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/teacher-document")]
    public class TeacherDocumentsController : PrivateDocumentsController
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public TeacherDocumentsController(IMediator mediator, ICurrentUserService currentUser, IDataProtectionProvider protection)
            : base(protection, "TeacherDocuments.Link.v1")
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        /// <summary>Teacher app: the logged-in teacher's own documents</summary>
        [HttpGet("my")]
        public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
        {
            if (await TeacherInServiceAsync(cancellationToken) is not Guid teacherId)
                return Forbidden("NotATeacher");

            return Ok(new ApiResponse { data = await _mediator.Send(new GetTeacherDocumentsQuery(teacherId), cancellationToken) });
        }

        /// <summary>Staff: a teacher's documents</summary>
        [StaffOnly]
        [HttpGet("teacher/{teacherId:guid}")]
        public async Task<IActionResult> GetByTeacher(Guid teacherId, CancellationToken cancellationToken)
            => Ok(new ApiResponse { data = await _mediator.Send(new GetTeacherDocumentsQuery(teacherId), cancellationToken) });

        /// <summary>Staff: adds or replaces the ID, or adds a certificate (form: teacherId, type, title, file)</summary>
        [StaffOnly]
        [HttpPost("upload")]
        [RequestSizeLimit(FamilyDocumentRules.MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = FamilyDocumentRules.MaxRequestBytes)]
        public async Task<IActionResult> Upload(
            [FromForm] Guid teacherId, [FromForm] TeacherDocumentType type, [FromForm] string? title,
            IFormFile? file, CancellationToken cancellationToken)
        {
            if (file is null) return BadRequest(new ApiResponse(400, "FileRequired"));

            try
            {
                await using var stream = file.OpenReadStream();
                var saved = await _mediator.Send(new SaveTeacherDocumentCommand(teacherId, type, title, file.Length, stream), cancellationToken);
                return Ok(new ApiResponse { message = "Uploaded Successfully", data = saved });
            }
            catch (FamilyDocumentException ex)
            {
                return BadRequest(new ApiResponse(400, ex.ErrorKey));
            }
        }

        /// <summary>Staff: deletes a document and its file</summary>
        [StaffOnly]
        [HttpDelete("delete/{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => await _mediator.Send(new DeleteTeacherDocumentCommand(id), cancellationToken)
                ? Ok(new ApiResponse { message = "Deleted Successfully" })
                : DocumentNotFound();

        /// <summary>The file, for staff or the teacher it belongs to</summary>
        [HttpGet("{id:guid}/file")]
        public async Task<IActionResult> GetFile(Guid id, CancellationToken cancellationToken)
            => await CanSeeAsync(id, cancellationToken) ? await SendFileAsync(id, cancellationToken) : DocumentNotFound();

        /// <summary>A two-minute link to the file (the teacher app opens PDFs with it). Same access check as the file.</summary>
        [HttpPost("{id:guid}/link")]
        public async Task<IActionResult> CreateLink(Guid id, CancellationToken cancellationToken)
            => await CanSeeAsync(id, cancellationToken) ? SendLink("api/teacher-document", id) : DocumentNotFound();

        /// <summary>Opens a link made by {id}/link</summary>
        [AllowAnonymous]
        [HttpGet("open")]
        public async Task<IActionResult> Open([FromQuery] string? ticket, CancellationToken cancellationToken)
            => ReadTicket(ticket) is Guid id ? await SendFileAsync(id, cancellationToken) : DocumentNotFound();

        private async Task<bool> CanSeeAsync(Guid documentId, CancellationToken cancellationToken)
        {
            if (_currentUser.IsStaff) return true;
            return await TeacherInServiceAsync(cancellationToken) is Guid teacherId
                && await _mediator.Send(new IsTeachersDocumentQuery(teacherId, documentId), cancellationToken);
        }

        /// <summary>
        /// The logged-in teacher, or null. App tokens do not expire, so a teacher whose service ended is refused here
        /// even when their app is still signed in.
        /// </summary>
        private async Task<Guid?> TeacherInServiceAsync(CancellationToken cancellationToken)
            => _currentUser.TeacherId is Guid teacherId && await _mediator.Send(new IsTeacherInServiceQuery(teacherId), cancellationToken)
                ? teacherId
                : null;

        private async Task<IActionResult> SendFileAsync(Guid id, CancellationToken cancellationToken)
            => SendFile(await _mediator.Send(new OpenTeacherDocumentQuery(id), cancellationToken));
    }
}
