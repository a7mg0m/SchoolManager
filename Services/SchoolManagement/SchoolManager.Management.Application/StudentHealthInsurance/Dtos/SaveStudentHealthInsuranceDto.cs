namespace SchoolManager.Management.Application
{
    public class SaveStudentHealthInsuranceDto
    {
        public Guid StudentId { get; set; }
        /// <summary>As written on the card (leading zeros and separators are kept); blank: none</summary>
        public string? InsuranceNumber { get; set; }
        /// <summary>Replaces the saved list; required, may be empty</summary>
        public List<Guid>? AcademicYearIds { get; set; }
    }
}
