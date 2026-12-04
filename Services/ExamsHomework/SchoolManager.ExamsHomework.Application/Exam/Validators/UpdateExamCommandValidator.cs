using FluentValidation;

namespace SchoolManager.ExamsHomework.Application
{
    public class UpdateExamCommandValidator : AbstractValidator<UpdateExamCommand>
    {
        public UpdateExamCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage("IdRequired");
            RuleFor(x => x.SubjectId).NotEmpty().WithMessage("SubjectRequired");
            RuleFor(x => x.GradeId).NotEmpty().WithMessage("GradeRequired");
            RuleFor(x => x.StageId).NotEmpty().WithMessage("StageRequired");
            RuleFor(x => x.AcademicYearId).NotEmpty().WithMessage("AcademicYearRequired");
            RuleFor(x => x.SemesterId).NotEmpty().WithMessage("SemesterRequired");
            // Midterm / Final / Second final: one exam for the whole grade
            RuleFor(x => x.SectionId).Must(s => s is null || s == Guid.Empty)
                .When(x => Domain.Exam.IsGradeWide(x.ExamType)).WithMessage("SectionNotAllowed");
        }
    }
}
