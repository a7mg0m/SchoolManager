using AutoMapper;
using BuildingBlocks;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolManager.Management.Application;

namespace SchoolManager.Management.API.Controllers
{
	/// <summary>
	/// Health insurance card data of a student (one per student). School staff with the permission on the Students
	/// page only; parents, teachers and drivers are refused.
	/// </summary>
	[StaffOnly]
	[ApiController]
	[Route("api/student-health-insurance")]
	public class StudentHealthInsurancesController : ControllerBase
	{
		private readonly IMediator _mediator;
		private readonly IMapper _mapper;
		private readonly IValidator<SaveStudentHealthInsuranceCommand> _saveValidator;

		public StudentHealthInsurancesController(
			IMediator mediator,
			IMapper mapper,
			IValidator<SaveStudentHealthInsuranceCommand> saveValidator)
		{
			_mediator = mediator;
			_mapper = mapper;
			_saveValidator = saveValidator;
		}

		/// <summary>The student's insurance data (null data when there is none; 404 StudentNotFound)</summary>
		[RequirePermission("/management/students", PermissionAction.View)]
		[HttpGet("get/{studentId:guid}")]
		public async Task<IActionResult> GetByStudentId(Guid studentId, CancellationToken cancellationToken)
		{
			Response.Headers.CacheControl = "private, no-store";
			try
			{
				var result = await _mediator.Send(new GetStudentHealthInsuranceByStudentIdQuery(studentId), cancellationToken);
				return Ok(new ApiResponse { data = result });
			}
			catch (StudentHealthInsuranceException ex)
			{
				return Refused(ex);
			}
		}

		/// <summary>Creates the student's insurance data, or replaces it when there is some</summary>
		[RequirePermission("/management/students", PermissionAction.Edit)]
		[HttpPost("create")]
		public Task<IActionResult> Create([FromBody] SaveStudentHealthInsuranceDto dto, CancellationToken cancellationToken)
			=> Save(dto, cancellationToken);

		/// <summary>Same as create (one per student)</summary>
		[RequirePermission("/management/students", PermissionAction.Edit)]
		[HttpPut("update")]
		public Task<IActionResult> Update([FromBody] SaveStudentHealthInsuranceDto dto, CancellationToken cancellationToken)
			=> Save(dto, cancellationToken);

		private async Task<IActionResult> Save(SaveStudentHealthInsuranceDto dto, CancellationToken cancellationToken)
		{
			var command = _mapper.Map<SaveStudentHealthInsuranceCommand>(dto);

			var validation = await _saveValidator.ValidateAsync(command, cancellationToken);
			if (!validation.IsValid)
			{
				var errors = validation.Errors.Select(e => e.ErrorMessage).Distinct().ToList();
				return BadRequest(new ApiResponse(400, errors.First()) { errors = errors });
			}

			try
			{
				var id = await _mediator.Send(command, cancellationToken);
				return Ok(new ApiResponse { InsertedId = id.ToString(), message = "Saved Successfully" });
			}
			catch (StudentHealthInsuranceException ex)
			{
				return Refused(ex);
			}
			catch (SaveConflictException)
			{
				return Conflict(new ApiResponse(409, "SaveConflict"));
			}
		}

		private IActionResult Refused(StudentHealthInsuranceException ex) => ex.ErrorKey switch
		{
			StudentHealthInsuranceException.StudentNotFound => NotFound(new ApiResponse(404, ex.ErrorKey)),
			StudentHealthInsuranceException.InsuranceNumberExists => Conflict(new ApiResponse(409, ex.ErrorKey)),
			_ => BadRequest(new ApiResponse(400, ex.ErrorKey))
		};
	}
}
