using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    /// <summary>The school health insurance card of a student (one per student)</summary>
    public sealed class StudentHealthInsurance : BaseEntity
    {
        public const int MaxInsuranceNumberLength = 50;

        public Guid StudentId { get; private set; }

        /// <summary>
        /// As written on the card: text, with its leading zeros and the separators between its parts.
        /// Not the national ID. Null when not known.
        /// </summary>
        public string? InsuranceNumber { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        /// <summary>The academic years the card covers</summary>
        public List<StudentHealthInsuranceYear> Years { get; private set; } = new();

        private StudentHealthInsurance() { }

        public StudentHealthInsurance(Guid studentId, string? insuranceNumber, IEnumerable<Guid> academicYearIds, AuditInfo auditInfo)
        {
            StudentId = studentId;
            Set(insuranceNumber, academicYearIds);
            AuditInfo = auditInfo;
        }

        /// <summary>Replaces the number and the list of years</summary>
        public void Update(string? insuranceNumber, IEnumerable<Guid> academicYearIds, AuditInfo auditInfo)
        {
            Set(insuranceNumber, academicYearIds);
            AuditInfo = auditInfo;
        }

        /// <summary>Trimmed; blank is null. Nothing inside the number is changed.</summary>
        public static string? NormalizeNumber(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private void Set(string? insuranceNumber, IEnumerable<Guid> academicYearIds)
        {
            InsuranceNumber = NormalizeNumber(insuranceNumber);

            // Years that stay keep their row
            var ids = academicYearIds.ToHashSet();
            Years.RemoveAll(y => !ids.Contains(y.AcademicYearId));
            foreach (var id in ids.Where(id => Years.All(y => y.AcademicYearId != id)))
                Years.Add(new StudentHealthInsuranceYear(Id, id));
        }
    }
}
