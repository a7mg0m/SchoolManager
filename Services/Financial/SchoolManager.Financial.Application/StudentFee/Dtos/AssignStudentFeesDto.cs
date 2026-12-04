namespace SchoolManager.Financial.Application
{
    public class AssignStudentFeesDto
    {
        /// <summary>Students to assign the fees to (one StudentFee is created per student).</summary>
        public List<Guid> StudentIds { get; set; } = new();

        /// <summary>Fees (from /api/fee) to include. They must all use the same currency.</summary>
        public List<Guid> FeeIds { get; set; } = new();

        /// <summary>Discount applied to each student's total (same currency as the fees).</summary>
        public decimal DiscountAmount { get; set; }

        public DateTime DueDate { get; set; }

        /// <summary>Academic year chosen in the admin; the selected fees must be of this year</summary>
        public Guid? AcademicYearId { get; set; }
        /// <summary>A percentage of each student's own total (0..100), used instead of DiscountAmount when set</summary>
        public decimal? DiscountPercent { get; set; }
    }
}
