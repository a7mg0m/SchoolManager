using BuildingBlocks.CQRS;

namespace SchoolManager.Financial.Application
{
    /// <summary>
    /// Assigns the selected fees to one or more students.
    /// One StudentFee is created per student, totalling the selected fees the student does not have yet in that
    /// academic year (a student who has them all is skipped). DiscountPercent (0..100), when set, is taken from each
    /// student's own total instead of DiscountAmount.
    /// </summary>
    public record AssignStudentFeesCommand(
        List<Guid> StudentIds,
        List<Guid> FeeIds,
        decimal DiscountAmount,
        DateTime DueDate,
        Guid? AcademicYearId = null,
        decimal? DiscountPercent = null
    ) : ICommand<List<Guid>>;
}
