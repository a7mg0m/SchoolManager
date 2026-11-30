using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    /// <summary>
    /// Parent app: the health insurance card of one of the parent's active children. Null when there is no insurance
    /// data; StudentHealthInsuranceException (StudentNotFound) when it is not their active child.
    /// </summary>
    public record GetMyChildHealthInsuranceQuery(Guid ParentId, Guid StudentId) : ICommand<ChildHealthInsuranceDto?>;
}
