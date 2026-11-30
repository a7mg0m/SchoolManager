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

        // Printed on the students' health insurance cards (the same for the whole school)
        public string? Governorate { get; private set; }
        public string? SpecialistClinic { get; private set; }
        public string? Hospital { get; private set; }
        public string? PrincipalName { get; private set; }
        public string? InsuranceBranchManager { get; private set; }

        public const int MaxGovernorateLength = 100;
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

        /// <summary>Replaces the insurance card details (trimmed; blank is null)</summary>
        public void SetCardDetails(string? governorate, string? specialistClinic, string? hospital, string? principalName, string? insuranceBranchManager)
        {
            static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

            Governorate = Clean(governorate);
            SpecialistClinic = Clean(specialistClinic);
            Hospital = Clean(hospital);
            PrincipalName = Clean(principalName);
            InsuranceBranchManager = Clean(insuranceBranchManager);
        }
    }
}
