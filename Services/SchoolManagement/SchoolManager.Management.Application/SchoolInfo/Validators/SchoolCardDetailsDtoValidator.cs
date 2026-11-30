using FluentValidation;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>Lengths of the insurance card details, without the spaces around them (they are trimmed when saved)</summary>
    public class SchoolCardDetailsDtoValidator : AbstractValidator<SchoolCardDetailsDto>
    {
        public SchoolCardDetailsDtoValidator()
        {
            RuleFor(x => x.Governorate).Must(v => Fits(v, Domain.SchoolInfo.MaxGovernorateLength)).WithMessage("GovernorateTooLong");
            RuleFor(x => x.SpecialistClinic).Must(v => Fits(v, Domain.SchoolInfo.MaxCardDetailLength)).WithMessage("SpecialistClinicTooLong");
            RuleFor(x => x.Hospital).Must(v => Fits(v, Domain.SchoolInfo.MaxCardDetailLength)).WithMessage("HospitalTooLong");
            RuleFor(x => x.PrincipalName).Must(v => Fits(v, Domain.SchoolInfo.MaxCardDetailLength)).WithMessage("PrincipalNameTooLong");
            RuleFor(x => x.InsuranceBranchManager).Must(v => Fits(v, Domain.SchoolInfo.MaxCardDetailLength)).WithMessage("InsuranceBranchManagerTooLong");
        }

        private static bool Fits(string? value, int max) => (value?.Trim().Length ?? 0) <= max;
    }
}
