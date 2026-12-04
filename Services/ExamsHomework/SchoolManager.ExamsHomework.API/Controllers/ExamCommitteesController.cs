using BuildingBlocks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManager.ExamsHomework.Application;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.API.Controllers
{
    /// <summary>
    /// Exam committees (لجان الامتحانات) of Midterm / Final exams: committees and seat numbers per academic year,
    /// proctors and attendance per exam. Staff need the permission on the Exam Committees page; a proctor (teacher or
    /// employee) assigned to a committee for an exam records its attendance; parents see their child's committee.
    /// </summary>
    [Authorize]
    [Route("api/exam-committee")]
    public class ExamCommitteesController(IMediator mediator, IManagementClient management, IPermissionChecker permissions) : ApiControllerBase
    {
        public record SeatsDto(Guid AcademicYearId, List<SeatAssignment>? Seats);
        public record GenerateSeatsDto(Guid AcademicYearId, int? StartNumber, bool RenumberAll, int? EndNumber = null);
        public record AddProctorDto(Guid CommitteeId, ProctorType ProctorType, Guid ProctorId, ProctorRole Role = ProctorRole.Proctor);

        // ---------- committees ----------

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.View)]
        [HttpGet("year/{academicYearId:guid}")]
        public async Task<IActionResult> GetByYear(Guid academicYearId, CancellationToken cancellationToken)
            => Ok(new ApiResponse { data = await mediator.Send(new GetCommitteesQuery(academicYearId), cancellationToken) });

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.View)]
        [HttpGet("get/{id:guid}")]
        public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
            => await mediator.Send(new GetCommitteeQuery(id), cancellationToken) is { } committee
                ? Ok(new ApiResponse { data = committee })
                : NotFound(new ApiResponse(404, "CommitteeNotFound"));

        /// <summary>This school's name (the default school of a new committee)</summary>
        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.View)]
        [HttpGet("default-school-name")]
        public async Task<IActionResult> DefaultSchoolName(CancellationToken cancellationToken)
            => Ok(new ApiResponse { data = await management.GetSchoolNameAsync(cancellationToken) });

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Add)]
        [HttpPost("create")]
        public Task<IActionResult> Create([FromBody] SaveCommitteeDto dto, CancellationToken cancellationToken)
            => Run(async () => Ok(new ApiResponse { InsertedId = (await mediator.Send(new SaveCommitteeCommand(null, dto), cancellationToken)).ToString() }));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpPut("update/{id:guid}")]
        public Task<IActionResult> Update(Guid id, [FromBody] SaveCommitteeDto dto, CancellationToken cancellationToken)
            => Run(async () =>
            {
                await mediator.Send(new SaveCommitteeCommand(id, dto), cancellationToken);
                return Ok(new ApiResponse { message = "Updated Successfully" });
            });

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Delete)]
        [HttpDelete("delete/{id:guid}")]
        public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => Run(async () => await mediator.Send(new DeleteCommitteeCommand(id), cancellationToken)
                ? Ok(new ApiResponse { message = "Deleted Successfully" })
                : NotFound(new ApiResponse(404, "CommitteeNotFound")));

        // ---------- students and seat numbers ----------

        /// <summary>Students of a grade not in a committee of the year yet</summary>
        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.View)]
        [HttpGet("candidates")]
        public async Task<IActionResult> Candidates([FromQuery] Guid academicYearId, [FromQuery] Guid gradeId, CancellationToken cancellationToken)
        {
            if (academicYearId == Guid.Empty || gradeId == Guid.Empty) return Refused("AcademicYearAndGradeRequired");
            return await mediator.Send(new GetCommitteeCandidatesQuery(academicYearId, gradeId), cancellationToken) is { } students
                ? Ok(new ApiResponse { data = students })
                : Refused("StudentsUnavailable");
        }

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpPost("{id:guid}/students")]
        public Task<IActionResult> AddStudents(Guid id, [FromBody] List<Guid>? studentIds, CancellationToken cancellationToken)
            => Run(async () => Ok(new ApiResponse { data = await mediator.Send(new AddCommitteeStudentsCommand(id, studentIds ?? new()), cancellationToken) }));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpDelete("{id:guid}/students/{studentId:guid}")]
        public async Task<IActionResult> RemoveStudent(Guid id, Guid studentId, CancellationToken cancellationToken)
            => await mediator.Send(new RemoveCommitteeStudentCommand(id, studentId), cancellationToken)
                ? Ok(new ApiResponse { message = "Deleted Successfully" })
                : NotFound(new ApiResponse(404, "StudentNotFound"));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpPut("seats")]
        public Task<IActionResult> SetSeats([FromBody] SeatsDto dto, CancellationToken cancellationToken)
            => Run(async () => Ok(new ApiResponse { data = await mediator.Send(new SetSeatNumbersCommand(dto.AcademicYearId, dto.Seats ?? new()), cancellationToken) }));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpPost("seats/generate")]
        public Task<IActionResult> GenerateSeats([FromBody] GenerateSeatsDto dto, CancellationToken cancellationToken)
            => Run(async () => Ok(new ApiResponse { data = await mediator.Send(new GenerateSeatNumbersCommand(dto.AcademicYearId, dto.StartNumber, dto.RenumberAll, dto.EndNumber), cancellationToken) }));

        // ---------- proctors (per exam) ----------

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.View)]
        [HttpGet("exam/{examId:guid}/overview")]
        public Task<IActionResult> ExamOverview(Guid examId, CancellationToken cancellationToken)
            => Run(async () => await mediator.Send(new GetExamCommitteesQuery(examId), cancellationToken) is { } overview
                ? Ok(new ApiResponse { data = overview })
                : NotFound(new ApiResponse(404, "ExamNotFound")));

        /// <summary>?type=1: teachers, 2: employees (available ones)</summary>
        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.View)]
        [HttpGet("proctor-options")]
        public Task<IActionResult> ProctorOptions([FromQuery] ProctorType type, CancellationToken cancellationToken)
            => Run(async () => await mediator.Send(new GetProctorOptionsQuery(type, Authorization), cancellationToken) is { } people
                ? Ok(new ApiResponse { data = people })
                : Refused("PeopleUnavailable"));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpPost("exam/{examId:guid}/proctors")]
        public Task<IActionResult> AddProctor(Guid examId, [FromBody] AddProctorDto dto, CancellationToken cancellationToken)
            => Run(async () => Ok(new ApiResponse
            {
                InsertedId = (await mediator.Send(new AddProctorCommand(examId, dto.CommitteeId, dto.ProctorType, dto.ProctorId, dto.Role, Authorization), cancellationToken)).ToString()
            }));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpDelete("proctors/{id:guid}")]
        public async Task<IActionResult> RemoveProctor(Guid id, CancellationToken cancellationToken)
            => await mediator.Send(new RemoveProctorCommand(id), cancellationToken)
                ? Ok(new ApiResponse { message = "Deleted Successfully" })
                : NotFound(new ApiResponse(404, "ProctorNotFound"));

        [StaffOnly]
        [RequirePermission("/exam/committees", PermissionAction.Edit)]
        [HttpPost("exam/{examId:guid}/proctors/copy-from/{fromExamId:guid}")]
        public Task<IActionResult> CopyProctors(Guid examId, Guid fromExamId, CancellationToken cancellationToken)
            => Run(async () => Ok(new ApiResponse { data = await mediator.Send(new CopyProctorsCommand(fromExamId, examId), cancellationToken) }));

        // ---------- proctors' own committees and attendance ----------

        /// <summary>
        /// The logged-in teacher's (teacher app) or employee's (admin site) committees on a day (today by default)
        /// </summary>
        [HttpGet("my")]
        public async Task<IActionResult> MyCommittees([FromQuery] DateOnly? date, CancellationToken cancellationToken)
        {
            if (Me() is not var (type, id)) return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotAProctor"));

            var committees = await mediator.Send(new GetMyCommitteesQuery(type, id, date ?? DateOnly.FromDateTime(DateTime.Now)), cancellationToken);
            var subjects = await management.GetSubjectNamesAsync(Authorization, cancellationToken);
            foreach (var c in committees)
                if (subjects.TryGetValue(c.SubjectId, out var name)) (c.SubjectNameAr, c.SubjectNameEn) = (name.Ar, name.En);
            return Ok(new ApiResponse { data = committees });
        }

        /// <summary>The committee's students for the exam with their attendance: its proctors, or staff who may view committees</summary>
        [HttpGet("exam/{examId:guid}/committee/{committeeId:guid}/sheet")]
        public async Task<IActionResult> Sheet(Guid examId, Guid committeeId, CancellationToken cancellationToken)
        {
            if (await RecorderAsync(examId, committeeId, PermissionAction.View, cancellationToken) is not { } recorder) return Forbidden();
            if (recorder.Result is not null) return recorder.Result;
            return await Run(async () => Ok(new ApiResponse { data = await mediator.Send(new GetAttendanceSheetQuery(examId, committeeId), cancellationToken) }));
        }

        /// <summary>Records attendance (one or many students): the committee's proctors for the exam, or staff who may edit committees</summary>
        [HttpPost("exam/{examId:guid}/committee/{committeeId:guid}/attendance")]
        public async Task<IActionResult> RecordAttendance(Guid examId, Guid committeeId, [FromBody] List<AttendanceItem>? items, CancellationToken cancellationToken)
        {
            if (await RecorderAsync(examId, committeeId, PermissionAction.Edit, cancellationToken) is not { } recorder) return Forbidden();
            if (recorder.Result is not null) return recorder.Result;
            return await Run(async () => Ok(new ApiResponse
            {
                message = "Saved Successfully",
                data = await mediator.Send(new RecordAttendanceCommand(examId, committeeId, items ?? new(), recorder.Type, recorder.Id), cancellationToken)
            }));
        }

        /// <summary>The exam's recorded attendance (results entry: absent students are flagged)</summary>
        [StaffOnly]
        [HttpGet("exam/{examId:guid}/attendance")]
        public async Task<IActionResult> ExamAttendance(Guid examId, CancellationToken cancellationToken)
            => Ok(new ApiResponse { data = await mediator.Send(new GetExamAttendanceQuery(examId), cancellationToken) });

        // ---------- parent app ----------

        /// <summary>The committee and seat number of one of the logged-in parent's children (null data: none that year)</summary>
        [HttpGet("my-child/{studentId:guid}")]
        public async Task<IActionResult> MyChildCommittee(Guid studentId, [FromQuery] Guid? academicYearId, CancellationToken cancellationToken)
        {
            if (CurrentParentId is null) return StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotAParent"));
            var children = await management.GetMyChildrenAsync(Authorization, cancellationToken);
            if (children is null) return Refused("ManagementUnavailable");
            var child = children.FirstOrDefault(c => c.Id == studentId);
            if (child is null) return NotFound(new ApiResponse(404, "StudentNotFound"));

            Response.Headers.CacheControl = "private, no-store";
            return Ok(new ApiResponse
            {
                data = await mediator.Send(new GetStudentCommitteeQuery(studentId, academicYearId ?? child.AcademicYearId), cancellationToken)
            });
        }

        // ---------- helpers ----------

        /// <summary>The logged-in teacher, or employee (staff), as a proctor</summary>
        private (ProctorType, Guid)? Me() =>
            CurrentTeacherId is Guid teacher ? (ProctorType.Teacher, teacher)
            : IsStaff && CurrentEmployeeId is Guid employee ? (ProctorType.Employee, employee)
            : null;

        private sealed record Recorder(AttendanceRecorderType Type, Guid Id, IActionResult? Result = null);

        /// <summary>
        /// Who may see / record this committee's attendance: one of its proctors for the exam, else staff with the
        /// permission on the Exam Committees page (as Admin). Null: nobody (403).
        /// </summary>
        private async Task<Recorder?> RecorderAsync(Guid examId, Guid committeeId, PermissionAction action, CancellationToken cancellationToken)
        {
            if (Me() is var (type, id) && await mediator.Send(new IsProctorQuery(examId, committeeId, type, id), cancellationToken))
                return new Recorder(type == ProctorType.Teacher ? AttendanceRecorderType.Teacher : AttendanceRecorderType.Employee, id);
            if (!IsStaff) return null;

            return await permissions.CheckAsync(Authorization, action, new[] { "/exam/committees" }, cancellationToken) switch
            {
                PermissionResult.Allowed => new Recorder(AttendanceRecorderType.Admin, CurrentUserId),
                PermissionResult.Unavailable => new Recorder(AttendanceRecorderType.Admin, CurrentUserId, Refused("PermissionCheckUnavailable")),
                PermissionResult.NotSignedIn => new Recorder(AttendanceRecorderType.Admin, CurrentUserId, Unauthorized(new ApiResponse(401, "Unauthorized"))),
                _ => null
            };
        }

        private ObjectResult Forbidden() => StatusCode(StatusCodes.Status403Forbidden, new ApiResponse(403, "NotAllowed"));

        private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
            }
            catch (DomainRuleException ex)
            {
                return Refused(ex.Code);
            }
        }
    }
}
