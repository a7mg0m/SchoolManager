namespace BuildingBlocks
{
    /// <summary>
    /// Custom JWT claims written by the Identity service at login and read by <see cref="ICurrentUserService"/>.
    /// Each one is only present when the user's profile is linked to that kind of person.
    /// </summary>
    public static class AppClaimTypes
    {
        /// <summary>Id of the Employee (Identity service) the user belongs to.</summary>
        public const string EmployeeId = "employee_id";

        /// <summary>Id of the Teacher (Management service) the user belongs to.</summary>
        public const string TeacherId = "teacher_id";

        /// <summary>Id of the Parent (Management service) the user belongs to.</summary>
        public const string ParentId = "parent_id";

        /// <summary>
        /// Id of the Student (Management service) the user is, for a student's own login. A student's token also
        /// carries the parent's ParentId, so the parent features work for the student, limited to the student.
        /// </summary>
        public const string StudentId = "student_id";

        /// <summary>Id of the Bus (Attendance service) whose driver the user is.</summary>
        public const string BusId = "bus_id";

        /// <summary>Role of the user (Identity service). Always present in tokens issued at login.</summary>
        public const string RoleId = "role_id";
    }
}
