using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    /// <summary>An academic year covered by a student's health insurance card</summary>
    public sealed class StudentHealthInsuranceYear : BaseEntity
    {
        public Guid StudentHealthInsuranceId { get; private set; }
        public Guid AcademicYearId { get; private set; }

        // Navigation
        public AcademicYear? AcademicYear { get; private set; }

        private StudentHealthInsuranceYear() { }

        public StudentHealthInsuranceYear(Guid studentHealthInsuranceId, Guid academicYearId)
        {
            StudentHealthInsuranceId = studentHealthInsuranceId;
            AcademicYearId = academicYearId;
        }
    }
}
