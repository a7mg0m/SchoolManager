using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    public class AttendanceRowDto
    {
        public Guid StudentId { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public int? SeatNumber { get; set; }
        /// <summary>Null until recorded</summary>
        public ExamAttendanceStatus? Status { get; set; }
        public TimeOnly? CheckInTime { get; set; }
        public TimeOnly? CheckOutTime { get; set; }
        public string? Notes { get; set; }
    }

    public class AttendanceSheetDto
    {
        public Guid ExamId { get; set; }
        public ExamType ExamType { get; set; }
        public Guid SubjectId { get; set; }
        public Guid GradeId { get; set; }
        public DateOnly ExamDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public Guid CommitteeId { get; set; }
        public int CommitteeNumber { get; set; }
        public string? Location { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        public bool NamesUnavailable { get; set; }
        public List<ProctorAssignmentDto> Proctors { get; set; } = new();
        /// <summary>By seat number, then name</summary>
        public List<AttendanceRowDto> Students { get; set; } = new();
    }

    /// <summary>The committee's students who sit the exam, with their attendance</summary>
    public record GetAttendanceSheetQuery(Guid ExamId, Guid CommitteeId) : IQuery<AttendanceSheetDto>;

    public class GetAttendanceSheetQueryHandler(
        IExamRepository exams,
        IExamCommitteeRepository committees,
        ICommitteeStudentRepository students,
        IExamCommitteeProctorRepository proctors,
        IExamAttendanceRepository attendance,
        IManagementClient management) : IQueryHandler<GetAttendanceSheetQuery, AttendanceSheetDto>
    {
        public async Task<AttendanceSheetDto> Handle(GetAttendanceSheetQuery query, CancellationToken cancellationToken)
        {
            var exam = await exams.GetByIdAsync(query.ExamId) ?? throw new DomainRuleException("ExamNotFound");
            if (!exam.HasCommittees) throw new DomainRuleException("ExamHasNoCommittees");
            var committee = await committees.GetByIdAsync(query.CommitteeId) ?? throw new DomainRuleException("CommitteeNotFound");
            if (committee.AcademicYearId != exam.AcademicYearId) throw new DomainRuleException("CommitteeNotInExamYear");

            var sitting = await CommitteeRules.SittingAsync(exam, await students.GetByCommitteeAsync(committee.Id, cancellationToken), exams, cancellationToken);
            var names = (await management.GetStudentsAsync(sitting.Select(r => r.StudentId).ToList(), cancellationToken))?.ToDictionary(s => s.Id);
            var marks = (await attendance.GetByExamAsync(exam.Id, null, cancellationToken)).ToDictionary(a => a.StudentId);

            return new AttendanceSheetDto
            {
                ExamId = exam.Id, ExamType = exam.ExamType, SubjectId = exam.SubjectId, GradeId = exam.GradeId,
                ExamDate = exam.ExamDate, StartTime = exam.StartTime, EndTime = exam.EndTime,
                CommitteeId = committee.Id, CommitteeNumber = committee.CommitteeNumber, Location = committee.Location, SchoolName = committee.SchoolName,
                NamesUnavailable = names is null,
                Proctors = (await proctors.GetByExamAsync(exam.Id, cancellationToken))
                    .Where(p => p.CommitteeId == committee.Id).OrderBy(p => p.Role).Select(ProctorAssignmentDto.From).ToList(),
                Students = sitting
                    .Select(r =>
                    {
                        var info = names?.GetValueOrDefault(r.StudentId);
                        var mark = marks.GetValueOrDefault(r.StudentId);
                        return new AttendanceRowDto
                        {
                            StudentId = r.StudentId, NameAr = info?.NameAr ?? string.Empty, NameEn = info?.NameEn ?? string.Empty,
                            SeatNumber = r.SeatNumber, Status = mark?.Status, CheckInTime = mark?.CheckInTime,
                            CheckOutTime = mark?.CheckOutTime, Notes = mark?.Notes
                        };
                    })
                    .OrderBy(s => s.SeatNumber ?? int.MaxValue).ThenBy(s => s.NameAr, CommitteeRules.NameOrder).ThenBy(s => s.NameEn)
                    .ToList()
            };
        }
    }

    public record AttendanceItem(Guid StudentId, ExamAttendanceStatus Status, TimeOnly? CheckInTime, TimeOnly? CheckOutTime, string? Notes);

    /// <summary>Records (or corrects) the attendance of students of the committee for the exam; answers how many</summary>
    public record RecordAttendanceCommand(Guid ExamId, Guid CommitteeId, List<AttendanceItem> Items, AttendanceRecorderType ByType, Guid ById)
        : ICommand<int>;

    public class RecordAttendanceCommandHandler(
        ICurrentUserService currentUser,
        IExamRepository exams,
        IExamCommitteeRepository committees,
        ICommitteeStudentRepository students,
        IExamAttendanceRepository attendance,
        IUnitOfWork unitOfWork) : ICommandHandler<RecordAttendanceCommand, int>
    {
        public const int MaxItems = 1000;

        public async Task<int> Handle(RecordAttendanceCommand command, CancellationToken cancellationToken)
        {
            var items = command.Items ?? new();
            if (items.Count == 0) throw new DomainRuleException("NoStudents");
            if (items.Count > MaxItems) throw new DomainRuleException("TooManyStudents");
            if (items.GroupBy(i => i.StudentId).Any(g => g.Count() > 1)) throw new DomainRuleException("DuplicateStudent");

            var exam = await exams.GetByIdAsync(command.ExamId) ?? throw new DomainRuleException("ExamNotFound");
            if (!exam.HasCommittees) throw new DomainRuleException("ExamHasNoCommittees");
            var committee = await committees.GetByIdAsync(command.CommitteeId) ?? throw new DomainRuleException("CommitteeNotFound");
            if (committee.AcademicYearId != exam.AcademicYearId) throw new DomainRuleException("CommitteeNotInExamYear");

            var sitting = (await CommitteeRules.SittingAsync(exam, await students.GetByCommitteeAsync(committee.Id, cancellationToken), exams, cancellationToken))
                .Select(r => r.StudentId).ToHashSet();
            var existing = (await attendance.GetByExamAsync(exam.Id, null, cancellationToken)).ToDictionary(a => a.StudentId);
            var now = DateTime.Now;

            foreach (var item in items)
            {
                if (!sitting.Contains(item.StudentId)) throw new DomainRuleException("StudentNotInCommittee");
                if (!existing.TryGetValue(item.StudentId, out var mark))
                {
                    mark = new ExamAttendance(exam.Id, item.StudentId);
                    mark.Record(committee.Id, item.Status, item.CheckInTime, item.CheckOutTime, item.Notes, command.ByType, command.ById,
                        new AuditInfo(now, currentUser.UserId));
                    await attendance.AddAsync(mark);
                }
                else
                {
                    mark.Record(committee.Id, item.Status, item.CheckInTime, item.CheckOutTime, item.Notes, command.ByType, command.ById,
                        mark.AuditInfo.Updated(now, currentUser.UserId));
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return items.Count;
        }
    }

    public record StudentAttendanceDto(Guid StudentId, ExamAttendanceStatus Status);

    /// <summary>The exam's recorded attendance (results entry flags absent students)</summary>
    public record GetExamAttendanceQuery(Guid ExamId) : IQuery<List<StudentAttendanceDto>>;

    public class GetExamAttendanceQueryHandler(IExamAttendanceRepository attendance) : IQueryHandler<GetExamAttendanceQuery, List<StudentAttendanceDto>>
    {
        public async Task<List<StudentAttendanceDto>> Handle(GetExamAttendanceQuery query, CancellationToken cancellationToken)
            => (await attendance.GetByExamAsync(query.ExamId, null, cancellationToken)).Select(a => new StudentAttendanceDto(a.StudentId, a.Status)).ToList();
    }
}
