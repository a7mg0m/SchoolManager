using BuildingBlocks;
using BuildingBlocks.CQRS;
using BuildingBlocks.Messaging;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	/// <summary>
	/// Deletes the teacher and queues a TeacherIntegrationEvent (Deleted) in the same transaction;
	/// the Identity service then deletes the teacher's User and UserProfile.
	/// </summary>
	public class DeleteTeacherCommandHandler : ICommandHandler<DeleteTeacherCommand, bool>
	{
		private readonly ITeacherRepository _repository;
		private readonly IUnitOfWork _unitOfWork;
		private readonly IIntegrationEventOutbox _outbox;
		private readonly ICurrentUserService _currentUser;
		private readonly ITeacherDocumentRepository _documents;
		private readonly IPrivateFileStorage _files;

		public DeleteTeacherCommandHandler(
			ITeacherRepository repository,
			IUnitOfWork unitOfWork,
			IIntegrationEventOutbox outbox,
			ICurrentUserService currentUser,
			ITeacherDocumentRepository documents,
			IPrivateFileStorage files)
		{
			_documents = documents;
			_files = files;
			_repository = repository;
			_unitOfWork = unitOfWork;
			_outbox = outbox;
			_currentUser = currentUser;
		}

		public async Task<bool> Handle(DeleteTeacherCommand request, CancellationToken cancellationToken)
		{
			var entity = await _repository.GetByIdAsync(request.Id);

			if (entity is null)
				return false;

			var documents = await _documents.GetByTeacherAsync(entity.Id, cancellationToken);
			foreach (var document in documents)
				_documents.Remove(document);

			_repository.Remove(entity);

			_outbox.Enqueue(Topics.ManagementTeachers, entity.Id.ToString(),
				TeacherEventFactory.Deleted(entity.Id, _currentUser.UserId));

			await _unitOfWork.SaveChangesAsync();
			_files.DeleteFiles(documents.Select(d => d.StoredName));

			return true;
		}
	}
}
