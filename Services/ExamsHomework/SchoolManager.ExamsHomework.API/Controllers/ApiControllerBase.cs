using BuildingBlocks;
using Microsoft.AspNetCore.Mvc;

namespace SchoolManager.ExamsHomework.API.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>The logged-in user (from the validated JWT), or Guid.Empty when anonymous.</summary>
        protected Guid CurrentUserId => CurrentUser.UserId;

        /// <summary>Employee id of the logged-in user, or null when the user is not an employee.</summary>
        protected Guid? CurrentEmployeeId => CurrentUser.EmployeeId;

        /// <summary>Teacher id of the logged-in user, or null when the user is not a teacher.</summary>
        protected Guid? CurrentTeacherId => CurrentUser.TeacherId;

        /// <summary>Parent id of the logged-in user, or null when the user is not a parent.</summary>
        protected Guid? CurrentParentId => CurrentUser.ParentId;

        protected bool IsStaff => CurrentUser.IsStaff;

        protected string Authorization => Request.Headers.Authorization.ToString();

        /// <summary>A refused rule: not found 404, already used / clash 409, another service down 503, else 400</summary>
        protected IActionResult Refused(string code) => code switch
        {
            _ when code.EndsWith("NotFound") => NotFound(new ApiResponse(404, code)),
            _ when code.EndsWith("Unavailable") => StatusCode(StatusCodes.Status503ServiceUnavailable, new ApiResponse(503, code)),
            "CommitteeNumberExists" or "StudentInAnotherCommittee" or "SeatNumberTaken" or "ProctorAlreadyAssigned"
                or "ProctorTimeConflict" or "CommitteeInUse" or "ResultApproved" or "ResultAlreadyApproved"
                => Conflict(new ApiResponse(409, code)),
            _ => BadRequest(new ApiResponse(400, code))
        };

        private ICurrentUserService CurrentUser =>
            HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();
    }
}
