using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    public sealed class SchoolInfo : BaseEntity
    {
        public NameLocalized Name { get; private set; }
        public string? Address { get; private set; }
        public string? Phone { get; private set; }
        public string? Email { get; private set; }
        public byte[]? Logo { get; private set; }

        /// <summary>Location on the map (WGS84 degrees); both set or both null</summary>
        public double? Latitude { get; private set; }
        public double? Longitude { get; private set; }

        // Where the school is and who runs it: shown in the apps and on the students' health insurance cards
        public string? Governorate { get; private set; }
        public string? City { get; private set; }
        public string? PrincipalName { get; private set; }

        // Printed on the students' health insurance cards only (the same for the whole school)
        public string? SpecialistClinic { get; private set; }
        public string? Hospital { get; private set; }
        public string? InsuranceBranchManager { get; private set; }

        public const int MaxGovernorateLength = 100;
        public const int MaxCityLength = 100;
        public const int MaxCardDetailLength = 200;

        public AuditInfo AuditInfo { get; private set; }

        /// <summary>School album: URLs of the uploaded files</summary>
        public List<SchoolAlbumItem> Album { get; private set; } = new();

        private SchoolInfo() { }

        public SchoolInfo(NameLocalized name, string? address, string? phone, string? email, byte[]? logo, double? latitude, double? longitude, AuditInfo auditInfo)
        {
            Name = name;
            Address = address;
            Phone = phone;
            Email = email;
            Logo = logo;
            Latitude = latitude;
            Longitude = longitude;
            AuditInfo = auditInfo;
        }

        public void Update(NameLocalized name, string? address, string? phone, string? email, byte[]? logo, double? latitude, double? longitude, AuditInfo auditInfo)
        {
            Name = name;
            Address = address;
            Phone = phone;
            Email = email;
            Logo = logo;
            Latitude = latitude;
            Longitude = longitude;
            AuditInfo = auditInfo;
        }

        /// <summary>Replaces the governorate, city and principal's name (trimmed; blank is null)</summary>
        public void SetSchoolDetails(string? governorate, string? city, string? principalName)
        {
            Governorate = Clean(governorate);
            City = Clean(city);
            PrincipalName = Clean(principalName);
        }

        /// <summary>Replaces the details printed only on the insurance cards (trimmed; blank is null)</summary>
        public void SetCardDetails(string? specialistClinic, string? hospital, string? insuranceBranchManager)
        {
            SpecialistClinic = Clean(specialistClinic);
            Hospital = Clean(hospital);
            InsuranceBranchManager = Clean(insuranceBranchManager);
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
