using AutoMapper;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	public class GetStudentHealthInsuranceByStudentIdQueryHandler : ICommandHandler<GetStudentHealthInsuranceByStudentIdQuery, StudentHealthInsuranceDto?>
	{
		private readonly IStudentHealthInsuranceRepository _repository;
		private readonly IStudentRepository _studentRepository;
		private readonly IMapper _mapper;

		public GetStudentHealthInsuranceByStudentIdQueryHandler(
			IStudentHealthInsuranceRepository repository, IStudentRepository studentRepository, IMapper mapper)
		{
			_repository = repository;
			_studentRepository = studentRepository;
			_mapper = mapper;
		}

		public async Task<StudentHealthInsuranceDto?> Handle(GetStudentHealthInsuranceByStudentIdQuery request, CancellationToken cancellationToken)
		{
			var entity = await _repository.GetDetailsByStudentIdAsync(request.StudentId, cancellationToken);
			if (entity is not null)
				return _mapper.Map<StudentHealthInsuranceDto>(entity);

			if (await _studentRepository.GetByIdAsync(request.StudentId) is null)
				throw new StudentHealthInsuranceException(StudentHealthInsuranceException.StudentNotFound);
			return null;
		}
	}
}
