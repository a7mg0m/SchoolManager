namespace BuildingBlocks
{
    /// <summary>A student's own login sees and does the parent features for themself only</summary>
    public static class StudentScope
    {
        /// <summary>
        /// True when the user is a student and <paramref name="studentId"/> is someone else (e.g. a brother or sister):
        /// the request must be refused as "student not found".
        /// </summary>
        public static bool IsOtherStudent(this ICurrentUserService user, Guid studentId)
            => user.StudentId is Guid me && me != studentId;

        /// <summary>A student: themself; otherwise <paramref name="requested"/> (null = all the parent's children)</summary>
        public static Guid? OwnStudentOr(this ICurrentUserService user, Guid? requested)
            => user.StudentId ?? requested;
    }
}
