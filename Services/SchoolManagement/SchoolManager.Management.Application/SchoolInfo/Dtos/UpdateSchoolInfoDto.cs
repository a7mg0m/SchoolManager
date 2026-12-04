namespace SchoolManager.Management.Application
{
    public class UpdateSchoolInfoDto
    {
        public Guid Id { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public byte[]? Logo { get; set; }

        /// <summary>School location on the map (WGS84 degrees); both or neither</summary>
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        /// <summary>Where the school is and who runs it (shown in the apps and on the insurance cards)</summary>
        public string? Governorate { get; set; }
        public string? City { get; set; }
        public string? PrincipalName { get; set; }

        /// <summary>Insurance card details: replaces all five; leave it out to keep the saved ones</summary>
        public SchoolCardDetailsDto? CardDetails { get; set; }
    }
}
