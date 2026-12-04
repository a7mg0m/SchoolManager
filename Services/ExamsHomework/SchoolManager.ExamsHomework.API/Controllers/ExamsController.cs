using BuildingBlocks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManager.ExamsHomework.Application;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.API.Controllers
{
    [Route("api/exam")]
    public class ExamsController : ApiControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IManagementClient _management;

        public ExamsController(IMediator mediator, IManagementClient management)
        {
            _mediator = mediator;
            _management = management;
        }

        /// <summary>
        /// Exams of one of the logged-in parent's children with the child's own results (parent app).
        /// The child must be one of the parent's children (checked with the Management service); otherwise 404.
        /// </summary>
        [Authorize]
        [HttpGet("my-child/{studentId}")]
        public async Task<IActionResult> GetMyChildExams(Guid studentId, [FromQuery] Guid? academicYearId, [FromQuery] Guid? semesterId, CancellationToken cancellationToken)
        {
            if (CurrentParentId is null)
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotAParent"));

            var authorization = Request.Headers.Authorization.ToString();
            var children = await _management.GetMyChildrenAsync(authorization, cancellationToken);
            if (children is null)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new ApiResponse(503, "ManagementUnavailable"));

            var child = children.FirstOrDefault(c => c.Id == studentId);
            if (child is null)
                return NotFound(new ApiResponse(404, "StudentNotFound"));

            // The academic year chosen in the app, else the child's own
            if (academicYearId is Guid year)
                child = child with { AcademicYearId = year };

            var subjectNames = await _management.GetSubjectNamesAsync(authorization, cancellationToken);
            var exams = await _mediator.Send(new GetChildExamsQuery(child, subjectNames, semesterId), cancellationToken);
            return Ok(new ApiResponse { data = exams });
        }

        /// <summary>
        /// Teacher app "student activity": the exams of a student the logged-in teacher teaches, with the student's
        /// results (?academicYearId= / ?semesterId=: chosen in the app). A student the teacher does not teach: 404.
        /// </summary>
        [Authorize]
        [HttpGet("my-student/{studentId}")]
        public async Task<IActionResult> GetMyStudentExams(Guid studentId, [FromQuery] Guid? academicYearId, [FromQuery] Guid? semesterId, CancellationToken cancellationToken)
        {
            if (CurrentTeacherId is null)
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotATeacher"));

            var authorization = Request.Headers.Authorization.ToString();
            var (student, unavailable) = await _management.GetTaughtStudentAsync(authorization, studentId, cancellationToken);
            if (unavailable)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new ApiResponse(503, "ManagementUnavailable"));
            if (student is null)
                return NotFound(new ApiResponse(404, "StudentNotTaught"));

            if (academicYearId is Guid year)
                student = student with { AcademicYearId = year };

            var subjectNames = await _management.GetSubjectNamesAsync(authorization, cancellationToken);
            var exams = await _mediator.Send(new GetChildExamsQuery(student, subjectNames, semesterId, AnswerModelAlways: true), cancellationToken);
            return Ok(new ApiResponse { data = exams });
        }

        [StaffOnly]
        [HttpGet("get-all")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetAllExamsQuery(), cancellationToken);
            return Ok(new ApiResponse { data = result });
        }

        [StaffOnly]
        [HttpGet("get/{id}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetExamByIdQuery(id), cancellationToken);
            if (result is null)
                return NotFound();

            return Ok(new ApiResponse { data = result });
        }

        /// <summary>Upload of an answer model (PDF or picture, up to 10 MB): answers its path, saved with the exam</summary>
        [StaffOnly]
        [RequirePermission("/exam/exams", PermissionAction.Add, OrAction = PermissionAction.Edit)]
        [HttpPost("upload-answer-model")]
        [RequestSizeLimit(AnswerModelUpload.MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = AnswerModelUpload.MaxRequestBytes)]
        public Task<IActionResult> UploadAnswerModel(IFormFile? file, [FromServices] IWebHostEnvironment environment, CancellationToken cancellationToken)
            => AnswerModelUpload.SaveAsync(file, environment, cancellationToken);

        [StaffOnly]
        [RequirePermission("/exam/exams", PermissionAction.Add)]
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] CreateExamDto dto, CancellationToken cancellationToken)
        {
            var markError = ValidateMarks(dto.Weight, dto.SuccessScore) ?? ValidateMonth(dto.ExamType, dto.Month) ?? ValidateSection(dto.ExamType, dto.SectionId);
            if (markError is not null)
                return BadRequest(new ApiResponse(400, markError));

            var command = new CreateExamCommand(dto.SubjectId, dto.StageId, dto.GradeId, dto.SectionId, dto.AcademicYearId,
                dto.SemesterId, dto.ExamType, dto.ExamDate, dto.StartTime, dto.EndTime, dto.Duration, dto.Weight, dto.SuccessScore, dto.AnswerModelUrl,
                dto.Month, OriginalExamId: dto.OriginalExamId);
            try
            {
                var id = await _mediator.Send(command, cancellationToken);
                return Ok(new ApiResponse { InsertedId = id.ToString() });
            }
            catch (ExamRuleException ex)
            {
                return BadRequest(new ApiResponse(400, ex.Code));
            }
        }

        [StaffOnly]
        [RequirePermission("/exam/exams", PermissionAction.Edit)]
        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UpdateExamCommand command, CancellationToken cancellationToken)
        {
            var markError = ValidateMarks(command.Weight, command.SuccessScore) ?? ValidateMonth(command.ExamType, command.Month) ?? ValidateSection(command.ExamType, command.SectionId);
            if (markError is not null)
                return BadRequest(new ApiResponse(400, markError));

            // The full mark can't drop below scores already given
            var results = await _mediator.Send(new GetExamResultsByExamIdQuery(command.Id), cancellationToken);
            if (results.Any(r => r.Score > command.Weight))
                return BadRequest(new ApiResponse(400, "WeightBelowExistingScores"));

            try
            {
                await _mediator.Send(command, cancellationToken);
            }
            catch (ExamRuleException ex)
            {
                return BadRequest(new ApiResponse(400, ex.Code));
            }
            catch (DomainRuleException ex)
            {
                return Refused(ex.Code);
            }
            return Ok(new ApiResponse { message = "Updated Successfully" });
        }

        /// <summary>Weight (full mark) must be > 0 and SuccessScore within 0..Weight</summary>
        private static string? ValidateMarks(double weight, double successScore)
        {
            if (!double.IsFinite(weight) || weight <= 0)
                return "WeightInvalid";
            if (!double.IsFinite(successScore) || successScore < 0 || successScore > weight)
                return "SuccessScoreInvalid";
            return null;
        }

        /// <summary>Midterm / Final / Second final: one exam for the whole grade, never for a section</summary>
        private static string? ValidateSection(Domain.ExamType examType, Guid? sectionId)
            => Exam.IsGradeWide(examType) && sectionId is Guid s && s != Guid.Empty ? "SectionNotAllowed" : null;

        /// <summary>A Monthly exam needs its month (1..12); for the other types the month is ignored</summary>
        private static string? ValidateMonth(Domain.ExamType examType, int? month)
        {
            if (examType != Domain.ExamType.Monthly)
                return null;
            if (month is null)
                return "MonthRequired";
            if (month is < 1 or > 12)
                return "MonthInvalid";
            return null;
        }

        [StaffOnly]
        [RequirePermission("/exam/exams", PermissionAction.Delete)]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                await _mediator.Send(new DeleteExamCommand(id), cancellationToken);
            }
            catch (ExamRuleException ex)
            {
                return BadRequest(new ApiResponse(400, ex.Code));
            }
            catch (DomainRuleException ex)
            {
                return Refused(ex.Code);
            }
            return Ok(new ApiResponse { message = "Deleted Successfully" });
        }

        /// <summary>Approves a Midterm / Final / Second final result: parents see it and are notified</summary>
        [StaffOnly]
        [RequirePermission("/exam/exams", PermissionAction.Edit)]
        [HttpPost("{id:guid}/approve-result")]
        public Task<IActionResult> ApproveResult(Guid id, CancellationToken cancellationToken)
            => Approval(new ApproveExamResultCommand(id), cancellationToken);

        /// <summary>Withdraws the approval: hidden from parents again, and scores can be changed</summary>
        [StaffOnly]
        [RequirePermission("/exam/exams", PermissionAction.Edit)]
        [HttpPost("{id:guid}/unapprove-result")]
        public Task<IActionResult> UnapproveResult(Guid id, CancellationToken cancellationToken)
            => Approval(new UnapproveExamResultCommand(id), cancellationToken);

        private async Task<IActionResult> Approval(BuildingBlocks.CQRS.ICommand<bool> command, CancellationToken cancellationToken)
        {
            try
            {
                return await _mediator.Send(command, cancellationToken)
                    ? Ok(new ApiResponse { message = "Saved Successfully" })
                    : NotFound(new ApiResponse(404, "ExamNotFound"));
            }
            catch (DomainRuleException ex)
            {
                return Refused(ex.Code);
            }
        }

        /// <summary>The Final exams of a grade in a year (with their second finals and scores by student), to decide promotion</summary>
        [StaffOnly]
        [HttpGet("promotion-finals")]
        public async Task<IActionResult> GetPromotionFinals([FromQuery] Guid academicYearId, [FromQuery] Guid gradeId, CancellationToken cancellationToken)
        {
            if (academicYearId == Guid.Empty || gradeId == Guid.Empty)
                return BadRequest(new ApiResponse(400, "AcademicYearAndGradeRequired"));
            var result = await _mediator.Send(new GetPromotionFinalsQuery(academicYearId, gradeId), cancellationToken);
            return Ok(new ApiResponse { data = result });
        }

        /// <summary>
        /// The students of a second final: those who failed its original Final, with their Final score. For a Final:
        /// the students who failed it. 404 for another type of exam.
        /// </summary>
        [StaffOnly]
        [HttpGet("second-final-students/{id}")]
        public async Task<IActionResult> GetSecondFinalStudents(Guid id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetSecondFinalStudentsQuery(id), cancellationToken);
            if (result is null) return NotFound(new ApiResponse(404, "ExamNotFound"));
            return Ok(new ApiResponse { data = result });
        }
    }
}
