namespace SchoolManager.Management.Application
{
    /// <summary>The insurance data was refused; ErrorKey is translated by the client. Never contains the number.</summary>
    public class StudentHealthInsuranceException(string errorKey) : Exception(errorKey)
    {
        public const string StudentNotFound = "StudentNotFound";
        public const string InsuranceNumberExists = "InsuranceNumberExists";
        public const string AcademicYearNotFound = "AcademicYearNotFound";

        public string ErrorKey { get; } = errorKey;
    }
}
