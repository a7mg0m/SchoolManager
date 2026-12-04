using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    /// <summary>Active children of a parent (the controller passes the parent id from the login token).</summary>
    /// <summary>StudentId: a student's own login, only that student</summary>
    public record GetMyChildrenQuery(Guid ParentId, Guid? StudentId = null) : ICommand<List<ChildDto>>;
}
