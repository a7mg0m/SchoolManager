namespace SchoolManager.Management.Application
{
    /// <summary>What a parent sees of their child's health insurance card (the same data as the printed card)</summary>
    public class ChildHealthInsuranceDto
    {
        public string? InsuranceNumber { get; set; }
        /// <summary>Names of the covered academic years, oldest first</summary>
        public List<string> Years { get; set; } = new();
        public string? SchoolNameAr { get; set; }
        public string? SchoolNameEn { get; set; }
        public string? SchoolAddress { get; set; }
        public string? Governorate { get; set; }
        public string? City { get; set; }
        public string? PrincipalName { get; set; }
        /// <summary>Name of the student's own academic year (the school ID side of the card)</summary>
        public string? AcademicYearName { get; set; }
        public SchoolCardDetailsDto CardDetails { get; set; } = new();
    }
}
