using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	public class SaveStudentHealthInsuranceCommandHandler : ICommandHandler<SaveStudentHealthInsuranceCommand, Guid>
	{
		private readonly ICurrentUserService _currentUser;
		private readonly IStudentHealthInsuranceRepository _repository;
		private readonly IStudentRepository _studentRepository;
		private readonly IAcademicYearRepository _academicYearRepository;
		private readonly IUnitOfWork _unitOfWork;
		private readonly IExclusiveTransaction _transaction;

		public SaveStudentHealthInsuranceCommandHandler(
			ICurrentUserService currentUser,
			IStudentHealthInsuranceRepository repository,
			IStudentRepository studentRepository,
			IAcademicYearRepository academicYearRepository,
			IUnitOfWork unitOfWork,
			IExclusiveTransaction transaction)
		{
			_currentUser = currentUser;
			_repository = repository;
			_studentRepository = studentRepository;
			_academicYearRepository = academicYearRepository;
			_unitOfWork = unitOfWork;
			_transaction = transaction;
		}

		// The checks and the save are one transaction: see IExclusiveTransaction
		public Task<Guid> Handle(SaveStudentHealthInsuranceCommand command, CancellationToken cancellationToken)
			=> _transaction.RunAsync(() => SaveAsync(command, cancellationToken), cancellationToken);

		private async Task<Guid> SaveAsync(SaveStudentHealthInsuranceCommand command, CancellationToken cancellationToken)
		{
			if (await _studentRepository.GetByIdAsync(command.StudentId) is null)
				throw new StudentHealthInsuranceException(StudentHealthInsuranceException.StudentNotFound);

			var number = StudentHealthInsurance.NormalizeNumber(command.InsuranceNumber);
			if (number is not null && await _repository.IsNumberUsedAsync(number, command.StudentId, cancellationToken))
				throw new StudentHealthInsuranceException(StudentHealthInsuranceException.InsuranceNumberExists);

			var yearIds = command.AcademicYearIds ?? new List<Guid>();
			var found = await _academicYearRepository.SearchAsync(y => yearIds.Contains(y.Id));
			if (yearIds.Except(found.Select(y => y.Id)).Any())
				throw new StudentHealthInsuranceException(StudentHealthInsuranceException.AcademicYearNotFound);

			var entity = await _repository.GetByStudentIdAsync(command.StudentId, cancellationToken);
			if (entity is null)
			{
				entity = new StudentHealthInsurance(command.StudentId, number, yearIds, new AuditInfo(DateTime.Now, _currentUser.UserId));
				await _repository.AddAsync(entity);
			}
			else
			{
				entity.Update(number, yearIds, entity.AuditInfo.Updated(DateTime.Now, _currentUser.UserId));
			}

			await _unitOfWork.SaveChangesAsync(cancellationToken);
			return entity.Id;
		}
	}
}
