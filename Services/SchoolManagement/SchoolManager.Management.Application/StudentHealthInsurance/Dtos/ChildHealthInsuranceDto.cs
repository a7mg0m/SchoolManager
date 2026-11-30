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
        public SchoolCardDetailsDto CardDetails { get; set; } = new();
    }
}
