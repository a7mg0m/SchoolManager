namespace SchoolManager.Management.Application
{
    public class ParentStudentDto
    {
        public Guid? Id { get; set; }
        public string FullNameAr { get; set; } = string.Empty;
        public string FullNameEn { get; set; } = string.Empty;
        public DateOnly DateOfBirth { get; set; }
        public string NationalId { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }

        /// <summary>The student's own login (parent app); empty = no login (an existing one is removed)</summary>
        public string? LoginName { get; set; }

        /// <summary>Required for a new login; empty keeps the current password</summary>
        public string? Password { get; set; }
        public string Address { get; set; } = string.Empty;
        /// <summary>Home location (map pin); both or neither</summary>
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public Guid GradeId { get; set; }
        public Guid? SectionId { get; set; }
        public Guid AcademicYearId { get; set; }
    }
}
