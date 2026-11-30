namespace SchoolManager.Management.Application
{
    /// <summary>
    /// School details printed on the students' health insurance cards. Not part of SchoolInfoDto, which anyone can
    /// read: staff read these from GET api/school-info/card-details.
    /// </summary>
    public class SchoolCardDetailsDto
    {
        public string? Governorate { get; set; }
        public string? SpecialistClinic { get; set; }
        public string? Hospital { get; set; }
        public string? PrincipalName { get; set; }
        public string? InsuranceBranchManager { get; set; }
    }
}
