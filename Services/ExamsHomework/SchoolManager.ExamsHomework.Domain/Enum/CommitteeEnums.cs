namespace SchoolManager.ExamsHomework.Domain
{
    /// <summary>Who a proctor is (values are stored and sent to the clients)</summary>
    public enum ProctorType
    {
        /// <summary>ProctorId is a Teacher id (Management service)</summary>
        Teacher = 1,
        /// <summary>ProctorId is an Employee id (Identity service)</summary>
        Employee = 2
    }

    /// <summary>رئيس لجنة / ملاحظ</summary>
    public enum ProctorRole
    {
        Head = 1,
        Proctor = 2
    }

    public enum ExamAttendanceStatus
    {
        Present = 1,
        Absent = 2,
        Late = 3,
        Excused = 4
    }

    /// <summary>Who recorded an attendance</summary>
    public enum AttendanceRecorderType
    {
        Teacher = 1,
        Employee = 2,
        /// <summary>School staff with the permission (RecordedById: their user id)</summary>
        Admin = 3
    }
}
