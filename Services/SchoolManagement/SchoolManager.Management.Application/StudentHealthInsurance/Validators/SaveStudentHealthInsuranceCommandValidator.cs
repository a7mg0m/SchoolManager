using FluentValidation;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    public class SaveStudentHealthInsuranceCommandValidator : AbstractValidator<SaveStudentHealthInsuranceCommand>
    {
        public SaveStudentHealthInsuranceCommandValidator()
        {
            RuleFor(x => x.StudentId).NotEmpty().WithMessage("StudentIdRequired");

            // Only the total length: the official format of the four parts is not confirmed
            RuleFor(x => x.InsuranceNumber)
                .Must(n => (StudentHealthInsurance.NormalizeNumber(n)?.Length ?? 0) <= StudentHealthInsurance.MaxInsuranceNumberLength)
                .WithMessage("InsuranceNumberTooLong");

            // Missing is not the same as empty: an empty list clears the years
            RuleFor(x => x.AcademicYearIds).NotNull().WithMessage("AcademicYearIdsRequired");
            RuleFor(x => x.AcademicYearIds)
                .Must(ids => ids!.Distinct().Count() == ids!.Count)
                .When(x => x.AcademicYearIds is not null)
                .WithMessage("DuplicateAcademicYear");
        }
    }
}
