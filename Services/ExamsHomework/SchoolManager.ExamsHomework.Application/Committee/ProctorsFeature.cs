using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    public class ExamCommitteeOverviewDto
    {
        public Guid CommitteeId { get; set; }
        public int CommitteeNumber { get; set; }
        public string? Location { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        /// <summary>Students of the committee who sit this exam</summary>
        public int StudentCount { get; set; }
        public int Present { get; set; }
        public int Late { get; set; }
        public int Absent { get; set; }
        public int Excused { get; set; }
        public List<ProctorAssignmentDto> Proctors { get; set; } = new();
    }

    public class ExamCommitteesDto
    {
        public Guid ExamId { get; set; }
        public ExamType ExamType { get; set; }
        public Guid SubjectId { get; set; }
        public Guid GradeId { get; set; }
        public Guid AcademicYearId { get; set; }
        public DateOnly ExamDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public bool IsResultApproved { get; set; }
        /// <summary>Committees with students who sit the exam, or with proctors</summary>
        public List<ExamCommitteeOverviewDto> Committees { get; set; } = new();
    }

    /// <summary>An exam's committees, students, proctors and attendance in numbers. Null when there is no such exam.</summary>
    public record GetExamCommitteesQuery(Guid ExamId) : ICommand<ExamCommitteesDto?>;

    public class GetExamCommitteesQueryHandler(
        IExamRepository exams,
        IExamCommitteeRepository committees,
        ICommitteeStudentRepository students,
        IExamCommitteeProctorRepository proctors,
        IExamAttendanceRepository attendance) : ICommandHandler<GetExamCommitteesQuery, ExamCommitteesDto?>
    {
        public async Task<ExamCommitteesDto?> Handle(GetExamCommitteesQuery query, CancellationToken cancellationToken)
        {
            var exam = await exams.GetByIdAsync(query.ExamId);
            if (exam is null) return null;
            if (!exam.HasCommittees) throw new DomainRuleException("ExamHasNoCommittees");

            var sitting = (await CommitteeRules.SittingAsync(exam, await students.GetByYearAsync(exam.AcademicYearId, cancellationToken), exams, cancellationToken))
                .GroupBy(r => r.CommitteeId).ToDictionary(g => g.Key, g => g.Count());
            var assigned = (await proctors.GetByExamAsync(exam.Id, cancellationToken)).GroupBy(p => p.CommitteeId).ToDictionary(g => g.Key, g => g.ToList());
            var marks = (await attendance.GetByExamAsync(exam.Id, null, cancellationToken)).GroupBy(a => a.CommitteeId).ToDictionary(g => g.Key, g => g.ToList());

            return new ExamCommitteesDto
            {
                ExamId = exam.Id, ExamType = exam.ExamType, SubjectId = exam.SubjectId, GradeId = exam.GradeId, AcademicYearId = exam.AcademicYearId,
                ExamDate = exam.ExamDate, StartTime = exam.StartTime, EndTime = exam.EndTime, IsResultApproved = exam.IsResultApproved,
                Committees = (await committees.GetByYearAsync(exam.AcademicYearId, cancellationToken))
                    .Where(c => sitting.ContainsKey(c.Id) || assigned.ContainsKey(c.Id))
                    .Select(c =>
                    {
                        var m = marks.GetValueOrDefault(c.Id) ?? new();
                        int Count(ExamAttendanceStatus s) => m.Count(a => a.Status == s);
                        return new ExamCommitteeOverviewDto
                        {
                            CommitteeId = c.Id, CommitteeNumber = c.CommitteeNumber, Location = c.Location, SchoolName = c.SchoolName,
                            StudentCount = sitting.GetValueOrDefault(c.Id),
                            Present = Count(ExamAttendanceStatus.Present), Late = Count(ExamAttendanceStatus.Late),
                            Absent = Count(ExamAttendanceStatus.Absent), Excused = Count(ExamAttendanceStatus.Excused),
                            Proctors = (assigned.GetValueOrDefault(c.Id) ?? new())
                                .OrderBy(p => p.Role).ThenBy(p => p.ProctorName, CommitteeRules.NameOrder)
                                .Select(ProctorAssignmentDto.From).ToList()
                        };
                    })
                    .ToList()
            };
        }
    }

    /// <summary>Teachers or employees who can be proctors (available ones, by name); null when the service could not answer</summary>
    public record GetProctorOptionsQuery(ProctorType Type, string Authorization) : ICommand<List<PersonOption>?>;

    public class GetProctorOptionsQueryHandler(IManagementClient management, IIdentityClient identity)
        : ICommandHandler<GetProctorOptionsQuery, List<PersonOption>?>
    {
        public async Task<List<PersonOption>?> Handle(GetProctorOptionsQuery query, CancellationToken cancellationToken)
        {
            var people = query.Type switch
            {
                ProctorType.Teacher => await management.GetTeachersAsync(cancellationToken),
                ProctorType.Employee => await identity.GetEmployeesAsync(query.Authorization, cancellationToken),
                _ => throw new DomainRuleException("ProctorTypeInvalid")
            };
            return people?.Where(p => p.IsAvailable).OrderBy(p => p.Name, CommitteeRules.NameOrder).ToList();
        }
    }

    /// <summary>Assigns a proctor to a committee for one exam; answers the assignment's id</summary>
    public record AddProctorCommand(Guid ExamId, Guid CommitteeId, ProctorType Type, Guid ProctorId, ProctorRole Role, string Authorization)
        : ICommand<Guid>;

    public class AddProctorCommandHandler(
        ICurrentUserService currentUser,
        IExamRepository exams,
        IExamCommitteeRepository committees,
        IExamCommitteeProctorRepository proctors,
        IManagementClient management,
        IIdentityClient identity,
        IUnitOfWork unitOfWork) : ICommandHandler<AddProctorCommand, Guid>
    {
        public async Task<Guid> Handle(AddProctorCommand command, CancellationToken cancellationToken)
        {
            var exam = await exams.GetByIdAsync(command.ExamId) ?? throw new DomainRuleException("ExamNotFound");
            var committee = await committees.GetByIdAsync(command.CommitteeId) ?? throw new DomainRuleException("CommitteeNotFound");
            if (!Enum.IsDefined(command.Type)) throw new DomainRuleException("ProctorTypeInvalid");
            if (await proctors.IsAssignedAsync(exam.Id, committee.Id, command.Type, command.ProctorId, cancellationToken))
                throw new DomainRuleException("ProctorAlreadyAssigned");

            // The person must exist and be available, in the service they belong to
            var people = command.Type == ProctorType.Teacher
                ? await management.GetTeachersAsync(cancellationToken)
                : await identity.GetEmployeesAsync(command.Authorization, cancellationToken);
            if (people is null) throw new DomainRuleException("PeopleUnavailable");
            var person = people.FirstOrDefault(p => p.Id == command.ProctorId);
            if (person is null || !person.IsAvailable) throw new DomainRuleException("ProctorNotFound");

            var theirs = await proctors.GetForPersonAsync(command.Type, command.ProctorId, exam.ExamDate, cancellationToken);
            if (theirs.Any(p => ExamCommitteeProctor.Clashes(exam, committee.Id, p.Exam!, p.CommitteeId)))
                throw new DomainRuleException("ProctorTimeConflict");

            var assignment = new ExamCommitteeProctor(exam, committee, command.Type, command.ProctorId, person.Name, command.Role,
                new AuditInfo(DateTime.Now, currentUser.UserId));
            await proctors.AddAsync(assignment);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return assignment.Id;
        }
    }

    public record RemoveProctorCommand(Guid Id) : ICommand<bool>;

    public class RemoveProctorCommandHandler(IExamCommitteeProctorRepository proctors, IUnitOfWork unitOfWork) : ICommandHandler<RemoveProctorCommand, bool>
    {
        public async Task<bool> Handle(RemoveProctorCommand command, CancellationToken cancellationToken)
        {
            var assignment = await proctors.GetByIdAsync(command.Id);
            if (assignment is null) return false;
            proctors.Remove(assignment);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    public record CopyProctorsResult(int Copied, int Skipped);

    /// <summary>
    /// Copies an exam's proctors (same committees and roles) to another exam of the same year. Proctors already there,
    /// or busy elsewhere at that time, are skipped.
    /// </summary>
    public record CopyProctorsCommand(Guid FromExamId, Guid ToExamId) : ICommand<CopyProctorsResult>;

    public class CopyProctorsCommandHandler(
        ICurrentUserService currentUser,
        IExamRepository exams,
        IExamCommitteeRepository committees,
        IExamCommitteeProctorRepository proctors,
        IUnitOfWork unitOfWork) : ICommandHandler<CopyProctorsCommand, CopyProctorsResult>
    {
        public async Task<CopyProctorsResult> Handle(CopyProctorsCommand command, CancellationToken cancellationToken)
        {
            if (command.FromExamId == command.ToExamId) throw new DomainRuleException("SameExam");
            var from = await exams.GetByIdAsync(command.FromExamId) ?? throw new DomainRuleException("ExamNotFound");
            var to = await exams.GetByIdAsync(command.ToExamId) ?? throw new DomainRuleException("ExamNotFound");
            if (!from.HasCommittees || !to.HasCommittees) throw new DomainRuleException("ExamHasNoCommittees");
            if (from.AcademicYearId != to.AcademicYearId) throw new DomainRuleException("ExamsNotSameYear");

            var source = await proctors.GetByExamAsync(from.Id, cancellationToken);
            var yearCommittees = (await committees.GetByYearAsync(to.AcademicYearId, cancellationToken)).ToDictionary(c => c.Id);
            var added = new List<ExamCommitteeProctor>();
            var skipped = 0;
            var now = DateTime.Now;

            foreach (var p in source.OrderBy(p => p.Role))
            {
                var committee = yearCommittees.GetValueOrDefault(p.CommitteeId);
                var theirs = await proctors.GetForPersonAsync(p.ProctorType, p.ProctorId, to.ExamDate, cancellationToken);
                var duplicate = theirs.Any(x => x.ExamId == to.Id && x.CommitteeId == p.CommitteeId)
                    || added.Any(x => x.IsPerson(p.ProctorType, p.ProctorId) && x.CommitteeId == p.CommitteeId);
                var clash = theirs.Any(x => ExamCommitteeProctor.Clashes(to, p.CommitteeId, x.Exam!, x.CommitteeId))
                    || added.Any(x => x.IsPerson(p.ProctorType, p.ProctorId) && x.CommitteeId != p.CommitteeId);
                if (committee is null || duplicate || clash)
                {
                    skipped++;
                    continue;
                }
                var copy = new ExamCommitteeProctor(to, committee, p.ProctorType, p.ProctorId, p.ProctorName, p.Role, new AuditInfo(now, currentUser.UserId));
                await proctors.AddAsync(copy);
                added.Add(copy);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new CopyProctorsResult(added.Count, skipped);
        }
    }

    public record IsProctorQuery(Guid ExamId, Guid CommitteeId, ProctorType Type, Guid ProctorId) : IQuery<bool>;

    public class IsProctorQueryHandler(IExamCommitteeProctorRepository proctors) : IQueryHandler<IsProctorQuery, bool>
    {
        public Task<bool> Handle(IsProctorQuery query, CancellationToken cancellationToken)
            => proctors.IsAssignedAsync(query.ExamId, query.CommitteeId, query.Type, query.ProctorId, cancellationToken);
    }

    /// <summary>A committee the person supervises for an exam (teacher app / admin site "My committees")</summary>
    public class MyCommitteeDto
    {
        public Guid AssignmentId { get; set; }
        public Guid ExamId { get; set; }
        public ExamType ExamType { get; set; }
        public Guid SubjectId { get; set; }
        public string SubjectNameAr { get; set; } = string.Empty;
        public string SubjectNameEn { get; set; } = string.Empty;
        public Guid GradeId { get; set; }
        public DateOnly ExamDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public Guid CommitteeId { get; set; }
        public int CommitteeNumber { get; set; }
        public string? Location { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        public ProctorRole Role { get; set; }
        public int StudentCount { get; set; }
        public int RecordedCount { get; set; }
    }

    /// <summary>The person's committees on a day, by time</summary>
    public record GetMyCommitteesQuery(ProctorType Type, Guid ProctorId, DateOnly Date) : IQuery<List<MyCommitteeDto>>;

    public class GetMyCommitteesQueryHandler(
        IExamRepository exams,
        ICommitteeStudentRepository students,
        IExamCommitteeProctorRepository proctors,
        IExamAttendanceRepository attendance) : IQueryHandler<GetMyCommitteesQuery, List<MyCommitteeDto>>
    {
        public async Task<List<MyCommitteeDto>> Handle(GetMyCommitteesQuery query, CancellationToken cancellationToken)
        {
            var result = new List<MyCommitteeDto>();
            foreach (var a in (await proctors.GetForPersonAsync(query.Type, query.ProctorId, query.Date, cancellationToken))
                         .OrderBy(a => a.Exam!.StartTime).ThenBy(a => a.Committee!.CommitteeNumber))
            {
                var exam = a.Exam!;
                var sitting = await CommitteeRules.SittingAsync(exam, await students.GetByCommitteeAsync(a.CommitteeId, cancellationToken), exams, cancellationToken);
                var recorded = (await attendance.GetByExamAsync(exam.Id, a.CommitteeId, cancellationToken)).Count;
                result.Add(new MyCommitteeDto
                {
                    AssignmentId = a.Id, ExamId = exam.Id, ExamType = exam.ExamType, SubjectId = exam.SubjectId, GradeId = exam.GradeId,
                    ExamDate = exam.ExamDate, StartTime = exam.StartTime, EndTime = exam.EndTime,
                    CommitteeId = a.CommitteeId, CommitteeNumber = a.Committee!.CommitteeNumber, Location = a.Committee.Location,
                    SchoolName = a.Committee.SchoolName, Role = a.Role, StudentCount = sitting.Count, RecordedCount = recorded
                });
            }
            return result;
        }
    }
}
