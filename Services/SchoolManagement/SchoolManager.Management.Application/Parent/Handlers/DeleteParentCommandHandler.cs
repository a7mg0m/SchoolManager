using BuildingBlocks;
using BuildingBlocks.CQRS;
using BuildingBlocks.Messaging;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	/// <summary>
	/// Deletes the parent with its students and queues a ParentIntegrationEvent (Deleted) in the same transaction;
	/// the Identity service then deletes the parent's User and UserProfile.
	/// </summary>
	public class DeleteParentCommandHandler : ICommandHandler<DeleteParentCommand, bool>
	{
		private readonly IParentRepository _repository;
		private readonly IUnitOfWork _unitOfWork;
		private readonly IStudentRepository _studentRepository;
		private readonly IIntegrationEventOutbox _outbox;
		private readonly ICurrentUserService _currentUser;

		private readonly IFamilyDocumentRepository _documents;
		private readonly IPrivateFileStorage _files;

		public DeleteParentCommandHandler(IParentRepository repository, IStudentRepository studentRepository, IUnitOfWork unitOfWork, IIntegrationEventOutbox outbox, ICurrentUserService currentUser, IFamilyDocumentRepository documents, IPrivateFileStorage files)
		{
			_documents = documents;
			_files = files;
			_studentRepository = studentRepository;
			_repository = repository;
			_unitOfWork = unitOfWork;
			_outbox = outbox;
			_currentUser = currentUser;
		}

		public async Task<bool> Handle(DeleteParentCommand request, CancellationToken cancellationToken)
		{
			var entity = await _repository.GetByIdWithStudentsAsync(request.Id);

			if (entity is null)
				return false;

			var documentFiles = await _documents.RemoveAsync(
				entity.Students.Select(s => s.Id).Append(entity.Id).ToList(), cancellationToken);

			foreach (var student in entity.Students.ToList())
				_studentRepository.Remove(student);

			foreach (var student in entity.Students.Where(s => s.LoginName is not null))
				_outbox.Enqueue(Topics.ManagementStudents, student.Id.ToString(), StudentAccount.Deleted(student.Id, _currentUser.UserId));

			_repository.Remove(entity);

			_outbox.Enqueue(Topics.ManagementParents, entity.Id.ToString(),
				ParentEventFactory.Deleted(entity.Id, _currentUser.UserId));

			await _unitOfWork.SaveChangesAsync();
			_files.DeleteFiles(documentFiles);

			return true;
		}
	}
}
