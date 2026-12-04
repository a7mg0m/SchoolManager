using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    /// <summary>
    /// Students of a grade who are not in any committee of the year yet, by name. Null when the Management service
    /// could not answer.
    /// </summary>
    public record GetCommitteeCandidatesQuery(Guid AcademicYearId, Guid GradeId) : ICommand<List<CommitteeStudentDto>?>;

    public class GetCommitteeCandidatesQueryHandler(ICommitteeStudentRepository students, IManagementClient management)
        : ICommandHandler<GetCommitteeCandidatesQuery, List<CommitteeStudentDto>?>
    {
        public async Task<List<CommitteeStudentDto>?> Handle(GetCommitteeCandidatesQuery query, CancellationToken cancellationToken)
        {
            var grade = await management.GetGradeStudentsAsync(query.AcademicYearId, query.GradeId, cancellationToken);
            if (grade is null) return null;
            var taken = (await students.GetByYearAsync(query.AcademicYearId, cancellationToken)).Select(r => r.StudentId).ToHashSet();
            return grade
                .Where(s => !taken.Contains(s.Id))
                .OrderBy(s => s.NameAr, CommitteeRules.NameOrder).ThenBy(s => s.NameEn)
                .Select(s => new CommitteeStudentDto { StudentId = s.Id, NameAr = s.NameAr, NameEn = s.NameEn, GradeId = s.GradeId })
                .ToList();
        }
    }

    /// <summary>Adds students to a committee (already in it: skipped). Answers how many were added.</summary>
    public record AddCommitteeStudentsCommand(Guid CommitteeId, List<Guid> StudentIds) : ICommand<int>;

    public class AddCommitteeStudentsCommandHandler(
        ICurrentUserService currentUser,
        IExamCommitteeRepository committees,
        ICommitteeStudentRepository students,
        IManagementClient management,
        IUnitOfWork unitOfWork) : ICommandHandler<AddCommitteeStudentsCommand, int>
    {
        public const int MaxStudents = 1000;

        public async Task<int> Handle(AddCommitteeStudentsCommand command, CancellationToken cancellationToken)
        {
            var ids = (command.StudentIds ?? new()).Where(id => id != Guid.Empty).Distinct().ToList();
            if (ids.Count == 0) throw new DomainRuleException("NoStudents");
            if (ids.Count > MaxStudents) throw new DomainRuleException("TooManyStudents");

            var committee = await committees.GetByIdAsync(command.CommitteeId) ?? throw new DomainRuleException("CommitteeNotFound");
            var infos = (await management.GetStudentsAsync(ids, cancellationToken) ?? throw new DomainRuleException("StudentsUnavailable"))
                .ToDictionary(s => s.Id);
            var inYear = (await students.GetByYearAsync(committee.AcademicYearId, cancellationToken)).ToDictionary(r => r.StudentId);

            var added = 0;
            var now = DateTime.Now;
            foreach (var id in ids)
            {
                var info = infos.GetValueOrDefault(id) ?? throw new DomainRuleException("StudentNotFound");
                if (!info.IsActive) throw new DomainRuleException("StudentNotActive");
                if (info.AcademicYearId != committee.AcademicYearId) throw new DomainRuleException("StudentNotInYear");
                if (inYear.TryGetValue(id, out var row))
                {
                    if (row.CommitteeId == committee.Id) continue;
                    throw new DomainRuleException("StudentInAnotherCommittee");
                }
                await students.AddAsync(new CommitteeStudent(committee, id, info.StageId, info.GradeId, new AuditInfo(now, currentUser.UserId)));
                added++;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return added;
        }
    }

    /// <summary>False when the student is not in that committee</summary>
    public record RemoveCommitteeStudentCommand(Guid CommitteeId, Guid StudentId) : ICommand<bool>;

    public class RemoveCommitteeStudentCommandHandler(ICommitteeStudentRepository students, IUnitOfWork unitOfWork)
        : ICommandHandler<RemoveCommitteeStudentCommand, bool>
    {
        public async Task<bool> Handle(RemoveCommitteeStudentCommand command, CancellationToken cancellationToken)
        {
            var row = (await students.GetByCommitteeAsync(command.CommitteeId, cancellationToken)).FirstOrDefault(r => r.StudentId == command.StudentId);
            if (row is null) return false;
            students.Remove(row);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    public record SeatAssignment(Guid StudentId, int? SeatNumber);

    /// <summary>Seat numbers typed by hand (null: none). Answers how many changed.</summary>
    public record SetSeatNumbersCommand(Guid AcademicYearId, List<SeatAssignment> Seats) : ICommand<int>;

    public class SetSeatNumbersCommandHandler(ICurrentUserService currentUser, ICommitteeStudentRepository students)
        : ICommandHandler<SetSeatNumbersCommand, int>
    {
        public async Task<int> Handle(SetSeatNumbersCommand command, CancellationToken cancellationToken)
        {
            var seats = command.Seats ?? new();
            if (seats.Count == 0) return 0;
            if (seats.GroupBy(s => s.StudentId).Any(g => g.Count() > 1)) throw new DomainRuleException("DuplicateStudent");
            if (seats.Any(s => s.SeatNumber is <= 0)) throw new DomainRuleException("SeatNumberInvalid");

            var rows = (await students.GetByYearAsync(command.AcademicYearId, cancellationToken)).ToDictionary(r => r.StudentId);
            var wanted = new Dictionary<Guid, int?>();
            foreach (var seat in seats)
            {
                if (!rows.ContainsKey(seat.StudentId)) throw new DomainRuleException("StudentNotInCommittee");
                wanted[seat.StudentId] = seat.SeatNumber;
            }

            // Unique in the year once everything is changed (so numbers can be swapped)
            var final = rows.Values.Select(r => wanted.TryGetValue(r.StudentId, out var s) ? s : r.SeatNumber).Where(s => s is not null);
            if (final.GroupBy(s => s).Any(g => g.Count() > 1)) throw new DomainRuleException("SeatNumberTaken");

            var changes = wanted
                .Where(w => rows[w.Key].SeatNumber != w.Value)
                .Select(w => (rows[w.Key], w.Value))
                .ToList();
            await students.AssignSeatsAsync(changes, currentUser.UserId, cancellationToken);
            return changes.Count;
        }
    }

    /// <summary>
    /// Seat numbers in committee-number order, then by student name. RenumberAll: everyone again from StartNumber (1 by
    /// default); otherwise only students without one, after the highest number used (and from StartNumber at least).
    /// EndNumber (optional): the last number that may be used; nothing changes when the students do not fit (SeatRangeTooSmall).
    /// Answers how many changed.
    /// </summary>
    public record GenerateSeatNumbersCommand(Guid AcademicYearId, int? StartNumber, bool RenumberAll, int? EndNumber = null) : ICommand<int>;

    public class GenerateSeatNumbersCommandHandler(
        ICurrentUserService currentUser,
        IExamCommitteeRepository committees,
        ICommitteeStudentRepository students,
        IManagementClient management) : ICommandHandler<GenerateSeatNumbersCommand, int>
    {
        public async Task<int> Handle(GenerateSeatNumbersCommand command, CancellationToken cancellationToken)
        {
            if (command.StartNumber is <= 0 || command.EndNumber is <= 0) throw new DomainRuleException("SeatNumberInvalid");
            if (command.EndNumber < (command.StartNumber ?? 1)) throw new DomainRuleException("SeatRangeInvalid");

            var rows = await students.GetByYearAsync(command.AcademicYearId, cancellationToken);
            if (rows.Count == 0) return 0;
            var order = (await committees.GetByYearAsync(command.AcademicYearId, cancellationToken))
                .ToDictionary(c => c.Id, c => c.CommitteeNumber);
            var names = (await management.GetStudentsAsync(rows.Select(r => r.StudentId).ToList(), cancellationToken)
                ?? throw new DomainRuleException("StudentsUnavailable")).ToDictionary(s => s.Id);

            var ordered = rows
                .OrderBy(r => order.GetValueOrDefault(r.CommitteeId, int.MaxValue))
                .ThenBy(r => names.GetValueOrDefault(r.StudentId)?.NameAr ?? string.Empty, CommitteeRules.NameOrder)
                .ThenBy(r => names.GetValueOrDefault(r.StudentId)?.NameEn ?? string.Empty)
                .ThenBy(r => r.StudentId)
                .ToList();

            var changes = new List<(CommitteeStudent, int?)>();
            if (command.RenumberAll)
            {
                var next = command.StartNumber ?? 1;
                foreach (var row in ordered)
                {
                    if (row.SeatNumber != next) changes.Add((row, next));
                    next++;
                }
            }
            else
            {
                var next = Math.Max(command.StartNumber ?? 1, (rows.Max(r => r.SeatNumber) ?? 0) + 1);
                foreach (var row in ordered.Where(r => r.SeatNumber is null))
                    changes.Add((row, next++));
            }

            if (command.EndNumber is int end && changes.Any(c => c.Item2 > end)) throw new DomainRuleException("SeatRangeTooSmall");

            await students.AssignSeatsAsync(changes, currentUser.UserId, cancellationToken);
            return changes.Count;
        }
    }

    /// <summary>Parent app: the child's committee and seat number in the year</summary>
    public class StudentCommitteeDto
    {
        public Guid CommitteeId { get; set; }
        public int CommitteeNumber { get; set; }
        public string? Location { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        public int? SeatNumber { get; set; }
    }

    /// <summary>Null when the student is in no committee that year</summary>
    public record GetStudentCommitteeQuery(Guid StudentId, Guid AcademicYearId) : ICommand<StudentCommitteeDto?>;

    public class GetStudentCommitteeQueryHandler(ICommitteeStudentRepository students) : ICommandHandler<GetStudentCommitteeQuery, StudentCommitteeDto?>
    {
        public async Task<StudentCommitteeDto?> Handle(GetStudentCommitteeQuery query, CancellationToken cancellationToken)
        {
            if (await students.GetForStudentAsync(query.AcademicYearId, query.StudentId, cancellationToken) is not var (row, committee))
                return null;
            return new StudentCommitteeDto
            {
                CommitteeId = committee.Id, CommitteeNumber = committee.CommitteeNumber, Location = committee.Location,
                SchoolName = committee.SchoolName, SeatNumber = row.SeatNumber
            };
        }
    }
}
