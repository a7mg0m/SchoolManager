namespace SchoolManager.Management.Application
{
    /// <summary>
    /// School details printed only on the students' health insurance cards. Not part of SchoolInfoDto, which anyone
    /// can read: staff read these from GET api/school-info/card-details. (Governorate, city and the principal's name
    /// are in SchoolInfoDto.)
    /// </summary>
    public class SchoolCardDetailsDto
    {
        public string? SpecialistClinic { get; set; }
        public string? Hospital { get; set; }
        public string? InsuranceBranchManager { get; set; }
    }
}
