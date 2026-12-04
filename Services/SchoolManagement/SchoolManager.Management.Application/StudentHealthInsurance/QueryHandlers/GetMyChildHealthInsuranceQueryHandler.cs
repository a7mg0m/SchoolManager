using AutoMapper;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	public class GetMyChildHealthInsuranceQueryHandler : ICommandHandler<GetMyChildHealthInsuranceQuery, ChildHealthInsuranceDto?>
	{
		private readonly IStudentHealthInsuranceRepository _repository;
		private readonly IStudentRepository _studentRepository;
		private readonly ISchoolInfoRepository _schoolInfoRepository;
		private readonly IAcademicYearRepository _academicYearRepository;
		private readonly IMapper _mapper;

		public GetMyChildHealthInsuranceQueryHandler(
			IStudentHealthInsuranceRepository repository,
			IStudentRepository studentRepository,
			ISchoolInfoRepository schoolInfoRepository,
			IAcademicYearRepository academicYearRepository,
			IMapper mapper)
		{
			_repository = repository;
			_studentRepository = studentRepository;
			_schoolInfoRepository = schoolInfoRepository;
			_academicYearRepository = academicYearRepository;
			_mapper = mapper;
		}

		public async Task<ChildHealthInsuranceDto?> Handle(GetMyChildHealthInsuranceQuery request, CancellationToken cancellationToken)
		{
			// The same rule as the family documents: only the parent's own, active children
			var student = await _studentRepository.GetByIdAsync(request.StudentId);
			if (student is null || !student.IsActive || student.ParentId != request.ParentId)
				throw new StudentHealthInsuranceException(StudentHealthInsuranceException.StudentNotFound);

			var insurance = await _repository.GetDetailsByStudentIdAsync(request.StudentId, cancellationToken);
			if (insurance is null || (insurance.InsuranceNumber is null && insurance.Years.Count == 0))
				return null;

			// The same school info as GET api/school-info/get
			var school = (await _schoolInfoRepository.GetAllAsync()).FirstOrDefault();
			var academicYear = await _academicYearRepository.GetByIdAsync(student.AcademicYearId);

			return new ChildHealthInsuranceDto
			{
				InsuranceNumber = insurance.InsuranceNumber,
				Years = insurance.Years.OrderBy(y => y.AcademicYear!.StartDate).Select(y => y.AcademicYear!.Name).ToList(),
				SchoolNameAr = school?.Name.Arabic,
				SchoolNameEn = school?.Name.English,
				SchoolAddress = school?.Address,
				Governorate = school?.Governorate,
				City = school?.City,
				PrincipalName = school?.PrincipalName,
				AcademicYearName = academicYear?.Name,
				CardDetails = school is null ? new SchoolCardDetailsDto() : _mapper.Map<SchoolCardDetailsDto>(school)
			};
		}
	}
}
