using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Financial.Domain;

namespace SchoolManager.Financial.Application
{
    public class AssignStudentFeesCommandHandler : ICommandHandler<AssignStudentFeesCommand, List<Guid>>
    {
        private readonly IStudentFeeRepository _repository;
        private readonly IFeesRepository _feesRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AssignStudentFeesCommandHandler(
            IStudentFeeRepository repository,
            IFeesRepository feesRepository,
            IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _feesRepository = feesRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<Guid>> Handle(AssignStudentFeesCommand command, CancellationToken cancellationToken)
        {
            var studentIds = (command.StudentIds ?? new()).Where(id => id != Guid.Empty).Distinct().ToList();
            var feeIds = (command.FeeIds ?? new()).Where(id => id != Guid.Empty).Distinct().ToList();

            if (studentIds.Count == 0)
                throw new DomainException("Select at least one student.");
            if (feeIds.Count == 0)
                throw new DomainException("Select at least one fee.");
            if (command.DueDate == default)
                throw new DomainException("Due date is required.");
            if (command.DiscountPercent is < 0 or > 100)
                throw new DomainException("The discount percentage must be between 0 and 100.");

            var fees = await _feesRepository.SearchAsync(f => feeIds.Contains(f.Id));
            if (fees.Count != feeIds.Count)
                throw new DomainException("One or more selected fees were not found.");

            var currencies = fees.Select(f => f.Amount.Currency.ToUpperInvariant()).Distinct().ToList();
            if (currencies.Count > 1)
                throw new DomainException($"Selected fees use different currencies ({string.Join(", ", currencies)}). Assign them separately.");

            // One academic year: the chosen one, else the fees' own (fees saved before years go with any year)
            var feeYears = fees.Where(f => f.AcademicYearId != null).Select(f => f.AcademicYearId!.Value).Distinct().ToList();
            if (feeYears.Count > 1)
                throw new DomainException("Selected fees belong to different academic years. Assign them separately.");
            if (command.AcademicYearId is Guid chosenYear && feeYears.Count == 1 && feeYears[0] != chosenYear)
                throw new DomainException("Selected fees do not belong to the chosen academic year.");
            var academicYearId = command.AcademicYearId ?? feeYears.FirstOrDefault() as Guid?;
            if (academicYearId == Guid.Empty) academicYearId = null;

            var currency = fees[0].Amount.Currency;

            // The fees each student already has in this academic year (a fee is never given twice)
            var existing = await _repository.SearchAsync(sf => studentIds.Contains(sf.StudentId) && sf.AcademicYearId == academicYearId);
            var hasFees = existing.GroupBy(sf => sf.StudentId)
                .ToDictionary(g => g.Key, g => g.SelectMany(sf => sf.Items).Select(i => i.FeeId).ToHashSet());

            var ids = new List<Guid>();
            foreach (var studentId in studentIds)
            {
                var missing = fees.Where(f => !(hasFees.TryGetValue(studentId, out var has) && has.Contains(f.Id))).ToList();
                if (missing.Count == 0)
                    continue; // already has all of them

                var total = new Money(missing.Sum(f => f.Amount.Amount), currency);
                if (command.DiscountPercent is null && command.DiscountAmount > total.Amount && missing.Count == fees.Count)
                    throw new DomainException("Discount cannot be greater than the total amount.");
                var discount = command.DiscountPercent is decimal percent
                    ? Math.Round(total.Amount * percent / 100, 2)
                    : Math.Min(command.DiscountAmount, total.Amount); // fewer fees for this student: never more than their total

                var studentFee = StudentFee.Assign(studentId, total, discount, command.DueDate, academicYearId,
                    missing.Select(f => new StudentFeeItem(f.Id, f.Amount.Amount)));
                await _repository.AddAsync(studentFee);
                ids.Add(studentFee.Id);
            }

            if (ids.Count == 0)
                throw new DomainException("The selected students already have all the selected fees.");

            await _unitOfWork.SaveChangesAsync();
            return ids;
        }
    }
}
