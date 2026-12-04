using BuildingBlocks;
using BuildingBlocks.CQRS;
using FluentValidation;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    public class CommitteeDto
    {
        public Guid Id { get; set; }
        public Guid AcademicYearId { get; set; }
        public int CommitteeNumber { get; set; }
        public string? Location { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        public Guid? StageId { get; set; }
        public Guid? GradeId { get; set; }
        public int StudentCount { get; set; }
        public int SeatedCount { get; set; }

        public static CommitteeDto From(ExamCommittee c, (int Students, int Seated) counts) => new()
        {
            Id = c.Id,
            AcademicYearId = c.AcademicYearId,
            CommitteeNumber = c.CommitteeNumber,
            Location = c.Location,
            SchoolName = c.SchoolName,
            StageId = c.StageId,
            GradeId = c.GradeId,
            StudentCount = counts.Students,
            SeatedCount = counts.Seated
        };
    }

    public class CommitteeDetailsDto : CommitteeDto
    {
        public List<CommitteeStudentDto> Students { get; set; } = new();
        /// <summary>The Management service could not give the students' names</summary>
        public bool NamesUnavailable { get; set; }
    }

    public class SaveCommitteeDto
    {
        /// <summary>Only when creating: the year can't change later</summary>
        public Guid AcademicYearId { get; set; }
        public int CommitteeNumber { get; set; }
        public string? Location { get; set; }
        /// <summary>Empty: this school's name</summary>
        public string? SchoolName { get; set; }
        public Guid? StageId { get; set; }
        public Guid? GradeId { get; set; }
    }

    // ---------- queries ----------

    public record GetCommitteesQuery(Guid AcademicYearId) : IQuery<List<CommitteeDto>>;

    public class GetCommitteesQueryHandler(IExamCommitteeRepository committees, ICommitteeStudentRepository students)
        : IQueryHandler<GetCommitteesQuery, List<CommitteeDto>>
    {
        public async Task<List<CommitteeDto>> Handle(GetCommitteesQuery query, CancellationToken cancellationToken)
        {
            var counts = await students.CountByCommitteeAsync(query.AcademicYearId, cancellationToken);
            return (await committees.GetByYearAsync(query.AcademicYearId, cancellationToken))
                .Select(c => CommitteeDto.From(c, counts.GetValueOrDefault(c.Id)))
                .ToList();
        }
    }

    /// <summary>Null when there is no such committee</summary>
    public record GetCommitteeQuery(Guid Id) : ICommand<CommitteeDetailsDto?>;

    public class GetCommitteeQueryHandler(IExamCommitteeRepository committees, ICommitteeStudentRepository students, IManagementClient management)
        : ICommandHandler<GetCommitteeQuery, CommitteeDetailsDto?>
    {
        public async Task<CommitteeDetailsDto?> Handle(GetCommitteeQuery query, CancellationToken cancellationToken)
        {
            var committee = await committees.GetByIdAsync(query.Id);
            if (committee is null) return null;

            var rows = await students.GetByCommitteeAsync(committee.Id, cancellationToken);
            var names = (await management.GetStudentsAsync(rows.Select(r => r.StudentId).ToList(), cancellationToken))?.ToDictionary(s => s.Id);
            var summary = CommitteeDto.From(committee, (rows.Count, rows.Count(r => r.SeatNumber is not null)));
            return new CommitteeDetailsDto
            {
                Id = summary.Id, AcademicYearId = summary.AcademicYearId, CommitteeNumber = summary.CommitteeNumber,
                Location = summary.Location, SchoolName = summary.SchoolName, StageId = summary.StageId, GradeId = summary.GradeId,
                StudentCount = summary.StudentCount, SeatedCount = summary.SeatedCount,
                NamesUnavailable = names is null,
                Students = rows
                    .Select(r =>
                    {
                        var info = names?.GetValueOrDefault(r.StudentId);
                        return new CommitteeStudentDto
                        {
                            StudentId = r.StudentId, NameAr = info?.NameAr ?? string.Empty, NameEn = info?.NameEn ?? string.Empty,
                            GradeId = r.GradeId, SeatNumber = r.SeatNumber
                        };
                    })
                    .OrderBy(s => s.SeatNumber ?? int.MaxValue).ThenBy(s => s.NameAr, CommitteeRules.NameOrder).ThenBy(s => s.NameEn)
                    .ToList()
            };
        }
    }

    // ---------- create / update / delete ----------

    /// <summary>Id null: create</summary>
    public record SaveCommitteeCommand(Guid? Id, SaveCommitteeDto Committee) : ICommand<Guid>;

    public class SaveCommitteeCommandValidator : AbstractValidator<SaveCommitteeCommand>
    {
        public SaveCommitteeCommandValidator()
        {
            RuleFor(x => x.Committee).NotNull().WithMessage("CommitteeRequired");
            RuleFor(x => x.Committee.AcademicYearId).NotEmpty().When(x => x.Id is null && x.Committee is not null).WithMessage("AcademicYearRequired");
            RuleFor(x => x.Committee.CommitteeNumber).GreaterThan(0).When(x => x.Committee is not null).WithMessage("CommitteeNumberInvalid");
            RuleFor(x => x.Committee.Location).Must(v => (v?.Trim().Length ?? 0) <= ExamCommittee.MaxLocationLength)
                .When(x => x.Committee is not null).WithMessage("LocationTooLong");
            RuleFor(x => x.Committee.SchoolName).Must(v => (v?.Trim().Length ?? 0) <= ExamCommittee.MaxSchoolNameLength)
                .When(x => x.Committee is not null).WithMessage("SchoolNameTooLong");
        }
    }

    public class SaveCommitteeCommandHandler(
        ICurrentUserService currentUser,
        IExamCommitteeRepository committees,
        ICommitteeStudentRepository students,
        IManagementClient management,
        IUnitOfWork unitOfWork) : ICommandHandler<SaveCommitteeCommand, Guid>
    {
        public async Task<Guid> Handle(SaveCommitteeCommand command, CancellationToken cancellationToken)
        {
            var dto = command.Committee;
            var school = string.IsNullOrWhiteSpace(dto.SchoolName)
                ? await management.GetSchoolNameAsync(cancellationToken) ?? throw new DomainRuleException("SchoolNameRequired")
                : dto.SchoolName;

            ExamCommittee committee;
            if (command.Id is not Guid id)
            {
                if (await committees.IsNumberUsedAsync(dto.AcademicYearId, dto.CommitteeNumber, null, cancellationToken))
                    throw new DomainRuleException("CommitteeNumberExists");
                committee = new ExamCommittee(dto.AcademicYearId, dto.CommitteeNumber, dto.Location, school, dto.StageId, dto.GradeId,
                    new AuditInfo(DateTime.Now, currentUser.UserId));
                await committees.AddAsync(committee);
            }
            else
            {
                committee = await committees.GetByIdAsync(id) ?? throw new DomainRuleException("CommitteeNotFound");
                if (await committees.IsNumberUsedAsync(committee.AcademicYearId, dto.CommitteeNumber, committee.Id, cancellationToken))
                    throw new DomainRuleException("CommitteeNumberExists");
                committee.Update(dto.CommitteeNumber, dto.Location, school, dto.StageId, dto.GradeId,
                    committee.AuditInfo.Updated(DateTime.Now, currentUser.UserId));
                // Its students must still be of its stage / grade
                if ((await students.GetByCommitteeAsync(committee.Id, cancellationToken)).Any(r => !committee.Accepts(r.StageId, r.GradeId)))
                    throw new DomainRuleException("StudentsOutsideGrade");
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return committee.Id;
        }
    }

    /// <summary>False when there is no such committee; its students go with it</summary>
    public record DeleteCommitteeCommand(Guid Id) : ICommand<bool>;

    public class DeleteCommitteeCommandHandler(IExamCommitteeRepository committees, IUnitOfWork unitOfWork)
        : ICommandHandler<DeleteCommitteeCommand, bool>
    {
        public async Task<bool> Handle(DeleteCommitteeCommand command, CancellationToken cancellationToken)
        {
            var committee = await committees.GetByIdAsync(command.Id);
            if (committee is null) return false;
            // Proctors and attendance are history: remove the proctors first; attendance keeps the committee
            if (await committees.IsInUseAsync(committee.Id, cancellationToken))
                throw new DomainRuleException("CommitteeInUse");
            committees.Remove(committee);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
