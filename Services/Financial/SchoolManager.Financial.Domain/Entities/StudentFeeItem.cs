namespace SchoolManager.Financial.Domain;

/// <summary>
/// One of the grade / school fees a student fee was made of (stored with the student fee). Lets the admin page
/// know which fees a student already has, so they are not given twice. Student fees saved before have none.
/// </summary>
public sealed class StudentFeeItem
{
    public Guid FeeId { get; private set; }

    /// <summary>The fee's amount when it was assigned (same currency as the student fee)</summary>
    public decimal Amount { get; private set; }

    private StudentFeeItem() { }

    public StudentFeeItem(Guid feeId, decimal amount)
    {
        FeeId = feeId;
        Amount = amount;
    }
}
