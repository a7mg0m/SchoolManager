using AutoMapper;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	public class StudentHealthInsuranceMappingProfile : Profile
	{
		public StudentHealthInsuranceMappingProfile()
		{
			CreateMap<SaveStudentHealthInsuranceDto, SaveStudentHealthInsuranceCommand>()
				.ConstructUsing(src => new SaveStudentHealthInsuranceCommand(src.StudentId, src.InsuranceNumber, src.AcademicYearIds))
				// Set by the constructor (otherwise a missing list would be mapped to an empty one)
				.ForAllMembers(o => o.Ignore());

			CreateMap<StudentHealthInsurance, StudentHealthInsuranceDto>()
				.ForMember(d => d.Years, o => o.MapFrom(s => s.Years.OrderBy(y => y.AcademicYear!.StartDate)));

			CreateMap<StudentHealthInsuranceYear, StudentHealthInsuranceYearDto>()
				.ForMember(d => d.Name, o => o.MapFrom(s => s.AcademicYear!.Name));
		}
	}
}
