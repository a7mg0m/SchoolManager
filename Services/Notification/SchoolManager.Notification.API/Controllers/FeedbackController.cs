using BuildingBlocks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManager.Notification.Application;
using SchoolManager.Notification.Domain;

namespace SchoolManager.Notification.API.Controllers
{
    /// <summary>
    /// Complaints &amp; suggestions: the parent / teacher / driver apps send and follow theirs (my); the admin area lists
    /// them all and replies. The sender is the parent / teacher / bus of the login token, never one sent by the app.
    /// </summary>
    [Route("api/feedback")]
    public class FeedbackController(IMediator mediator, IManagementClient management) : ApiControllerBase
    {
        /// <summary>Which app user is calling (null: not a parent / teacher / driver)</summary>
        private (FeedbackSenderType Type, Guid Id)? Sender =>
            CurrentStudentId is Guid s ? (FeedbackSenderType.Student, s)
            : CurrentParentId is Guid p ? (FeedbackSenderType.Parent, p)
            : CurrentTeacherId is Guid t ? (FeedbackSenderType.Teacher, t)
            : CurrentBusId is Guid b ? (FeedbackSenderType.Driver, b)
            : null;

        private bool IsAppUser => Sender is not null;

        /// <summary>App: send a complaint / suggestion { type: 1|2, subject, message, senderName, studentId?, studentName?, academicYearId? }</summary>
        [Authorize]
        [HttpPost("my")]
        public async Task<IActionResult> Submit([FromBody] SubmitFeedbackDto dto, CancellationToken cancellationToken)
        {
            if (Sender is not (FeedbackSenderType type, Guid id))
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotAnAppUser"));
            if (!Enum.IsDefined(dto.Type)) return BadRequest(new ApiResponse(400, "FeedbackTypeInvalid"));
            if (string.IsNullOrWhiteSpace(dto.Subject)) return BadRequest(new ApiResponse(400, "SubjectRequired"));
            if (string.IsNullOrWhiteSpace(dto.Message)) return BadRequest(new ApiResponse(400, "MessageRequired"));

            // A parent's child must be theirs (Management)
            if (type == FeedbackSenderType.Parent && dto.StudentId is Guid studentId && studentId != Guid.Empty)
            {
                var children = await management.GetMyChildrenAsync(Request.Headers.Authorization.ToString(), cancellationToken);
                if (children is null) return StatusCode(StatusCodes.Status503ServiceUnavailable, new ApiResponse(503, "ManagementUnavailable"));
                if (children.All(c => c.Id != studentId)) return NotFound(new ApiResponse(404, "StudentNotFound"));
            }

            // A student writes about themself
            if (type == FeedbackSenderType.Student)
                dto.StudentId = id;

            var result = await mediator.Send(new SubmitFeedbackCommand(dto, type, id, CurrentUserId), cancellationToken);
            return Ok(new ApiResponse { data = result, message = "Created Successfully" });
        }

        /// <summary>App: what I sent, newest first, with the school's replies</summary>
        [Authorize]
        [HttpGet("my")]
        public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
        {
            if (Sender is not (FeedbackSenderType type, Guid id))
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotAnAppUser"));
            return Ok(new ApiResponse { data = await mediator.Send(new GetMyFeedbackQuery(type, id), cancellationToken) });
        }

        /// <summary>Admin: all of them (?type=1|2&amp;status=1..4&amp;senderType=1..3), newest first</summary>
        [Authorize]
        [HttpGet("get-all")]
        public async Task<IActionResult> GetAll([FromQuery] FeedbackType? type, [FromQuery] FeedbackStatus? status,
            [FromQuery] FeedbackSenderType? senderType, CancellationToken cancellationToken)
        {
            if (IsAppUser) return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "Forbidden"));
            return Ok(new ApiResponse { data = await mediator.Send(new GetAllFeedbackQuery(type, status, senderType), cancellationToken) });
        }

        /// <summary>Admin: reply and / or change the status { reply?, status }; a new reply notifies the sender</summary>
        [Authorize]
        [HttpPut("reply/{id}")]
        public async Task<IActionResult> Reply(Guid id, [FromBody] ReplyFeedbackDto dto, CancellationToken cancellationToken)
        {
            if (IsAppUser) return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "Forbidden"));
            if (!Enum.IsDefined(dto.Status)) return BadRequest(new ApiResponse(400, "FeedbackStatusInvalid"));
            var result = await mediator.Send(new ReplyFeedbackCommand(id, dto.Reply, dto.Status), cancellationToken);
            if (result is null) return NotFound(new ApiResponse(404, "FeedbackNotFound"));
            return Ok(new ApiResponse { data = result, message = "Updated Successfully" });
        }

        /// <summary>Admin: delete one</summary>
        [Authorize]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            if (IsAppUser) return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "Forbidden"));
            if (!await mediator.Send(new DeleteFeedbackCommand(id), cancellationToken)) return NotFound(new ApiResponse(404, "FeedbackNotFound"));
            return Ok(new ApiResponse { message = "Deleted Successfully" });
        }
    }
}
