using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	public class DeleteStudentCommandHandler : ICommandHandler<DeleteStudentCommand, bool>
	{
		private readonly IStudentRepository _repository;
		private readonly IUnitOfWork _unitOfWork;

		private readonly IFamilyDocumentRepository _documents;
		private readonly IPrivateFileStorage _files;

		public DeleteStudentCommandHandler(IStudentRepository repository, IUnitOfWork unitOfWork, IFamilyDocumentRepository documents, IPrivateFileStorage files)
		{
			_documents = documents;
			_files = files;
			_repository = repository;
			_unitOfWork = unitOfWork;
		}

		public async Task<bool> Handle(DeleteStudentCommand request, CancellationToken cancellationToken)
		{
			var entity = await _repository.GetByIdAsync(request.Id);

			if (entity is null)
				return false;

			_repository.Remove(entity);
			var documentFiles = await _documents.RemoveAsync([entity.Id], cancellationToken);

			await _unitOfWork.SaveChangesAsync();
			_files.DeleteFiles(documentFiles);

			return true;
		}
	}
}
