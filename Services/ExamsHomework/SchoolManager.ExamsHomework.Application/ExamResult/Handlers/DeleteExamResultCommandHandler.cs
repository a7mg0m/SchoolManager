using BuildingBlocks;
using BuildingBlocks.CQRS;
using MediatR;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    public class DeleteExamResultCommandHandler : ICommandHandler<DeleteExamResultCommand>
    {
        private readonly IExamResultRepository _repository;
        private readonly IUnitOfWork _unitOfWork;

        private readonly IExamRepository _exams;

        public DeleteExamResultCommandHandler(IExamResultRepository repository, IUnitOfWork unitOfWork, IExamRepository exams)
        {
            _exams = exams;
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Unit> Handle(DeleteExamResultCommand command, CancellationToken cancellationToken)
        {
            var entity = await _repository.GetByIdAsync(command.Id)
                ?? throw new KeyNotFoundException($"ExamResult {command.Id} not found");
            (await _exams.GetByIdAsync(entity.ExamId))?.EnsureResultsEditable();

            _repository.Remove(entity);
            await _unitOfWork.SaveChangesAsync();

            return Unit.Value;
        }
    }
}
