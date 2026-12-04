namespace SchoolManager.ExamsHomework.Domain
{
    /// <summary>A rule of the exams domain was broken; Code is an error key the clients translate</summary>
    public class DomainRuleException(string code) : Exception(code)
    {
        public string Code { get; } = code;
    }
}
