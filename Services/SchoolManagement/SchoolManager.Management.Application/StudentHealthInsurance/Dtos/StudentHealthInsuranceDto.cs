namespace SchoolManager.Management.Application
{
    public class StudentHealthInsuranceDto
    {
        public Guid Id { get; set; }
        public Guid StudentId { get; set; }
        public string? InsuranceNumber { get; set; }
        /// <summary>Covered academic years, oldest first</summary>
        public List<StudentHealthInsuranceYearDto> Years { get; set; } = new();
    }

    public class StudentHealthInsuranceYearDto
    {
        public Guid AcademicYearId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
