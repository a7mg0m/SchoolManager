using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>A document as the clients see it (the file itself is read from get/{id}/file)</summary>
    public record FamilyDocumentDto(Guid Id, Guid OwnerId, FamilyDocumentType Type, string ContentType, long Size, DateTime UploadedOn)
    {
        public static FamilyDocumentDto From(FamilyDocument d) => new(d.Id, d.OwnerId, d.Type, d.ContentType, d.Size, d.UploadedOn);
    }

    /// <summary>A document's file; the caller disposes Content</summary>
    public record FamilyDocumentFile(Stream Content, string ContentType);

    /// <summary>
    /// Documents of a parent and of their students.
    /// ActiveOnly: only the children the parent app shows.
    /// </summary>
    public record GetFamilyDocumentsQuery(Guid ParentId, bool ActiveOnly) : IQuery<List<FamilyDocumentDto>>;

    public class GetFamilyDocumentsQueryHandler(
        IStudentRepository students,
        IFamilyDocumentRepository documents) : IQueryHandler<GetFamilyDocumentsQuery, List<FamilyDocumentDto>>
    {
        public async Task<List<FamilyDocumentDto>> Handle(GetFamilyDocumentsQuery request, CancellationToken cancellationToken)
        {
            var children = await students.SearchAsync(s => s.ParentId == request.ParentId && (!request.ActiveOnly || s.IsActive));
            var owners = children.Select(s => s.Id).Append(request.ParentId).ToList();
            var found = await documents.GetByOwnersAsync(owners, cancellationToken);
            return found.OrderBy(d => d.Type).Select(FamilyDocumentDto.From).ToList();
        }
    }

    /// <summary>Whether this parent may see the document: their own ID, or a document of one of their active children</summary>
    public record CanParentSeeDocumentQuery(Guid ParentId, Guid DocumentId) : IQuery<bool>;

    public class CanParentSeeDocumentQueryHandler(
        IStudentRepository students,
        IFamilyDocumentRepository documents) : IQueryHandler<CanParentSeeDocumentQuery, bool>
    {
        public async Task<bool> Handle(CanParentSeeDocumentQuery request, CancellationToken cancellationToken)
        {
            var document = await documents.GetByIdAsync(request.DocumentId);
            if (document is null) return false;
            if (document.Type == FamilyDocumentType.ParentNationalId) return document.OwnerId == request.ParentId;

            var student = await students.GetByIdAsync(document.OwnerId);
            return student is not null && student.IsActive && student.ParentId == request.ParentId;
        }
    }

    /// <summary>Opens the file (null when missing). The controller checks who is asking before sending this.</summary>
    public record OpenFamilyDocumentQuery(Guid DocumentId) : IQuery<FamilyDocumentFile?>;

    public class OpenFamilyDocumentQueryHandler(
        IFamilyDocumentRepository documents,
        IPrivateFileStorage files) : IQueryHandler<OpenFamilyDocumentQuery, FamilyDocumentFile?>
    {
        public async Task<FamilyDocumentFile?> Handle(OpenFamilyDocumentQuery request, CancellationToken cancellationToken)
        {
            var document = await documents.GetByIdAsync(request.DocumentId);
            if (document is null) return null;
            var content = files.OpenRead(document.StoredName);
            return content is null ? null : new FamilyDocumentFile(content, document.ContentType);
        }
    }

    /// <summary>Adds the owner's document of this type, or replaces it (the old file is deleted). Content must be seekable.</summary>
    public record SaveFamilyDocumentCommand(Guid OwnerId, FamilyDocumentType Type, long Size, Stream Content) : ICommand<FamilyDocumentDto>;

    public class SaveFamilyDocumentCommandHandler(
        ICurrentUserService currentUser,
        IParentRepository parents,
        IStudentRepository students,
        IFamilyDocumentRepository documents,
        IPrivateFileStorage files,
        IUnitOfWork unitOfWork) : ICommandHandler<SaveFamilyDocumentCommand, FamilyDocumentDto>
    {
        public async Task<FamilyDocumentDto> Handle(SaveFamilyDocumentCommand command, CancellationToken cancellationToken)
        {
            if (!Enum.IsDefined(command.Type)) throw new FamilyDocumentException("DocumentTypeInvalid");
            if (command.Size == 0) throw new FamilyDocumentException("FileRequired");
            if (command.Size > FamilyDocumentRules.MaxBytes) throw new FamilyDocumentException("FileTooLarge");

            var ownerExists = command.Type == FamilyDocumentType.ParentNationalId
                ? await parents.GetByIdAsync(command.OwnerId) is not null
                : await students.GetByIdAsync(command.OwnerId) is not null;
            if (!ownerExists) throw new FamilyDocumentException("OwnerNotFound");

            var header = new byte[FamilyDocumentRules.HeaderLength];
            var read = await command.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
            var kind = FamilyDocumentRules.Detect(header.AsSpan(0, read), command.Type)
                ?? throw new FamilyDocumentException("FileTypeNotAllowed");
            command.Content.Position = 0;

            var existing = (await documents.GetByOwnersAsync([command.OwnerId], cancellationToken))
                .FirstOrDefault(d => d.Type == command.Type);
            var oldName = existing?.StoredName;

            var storedName = await files.SaveAsync(command.Content, kind.Extension, cancellationToken);
            var audit = new AuditInfo(DateTime.Now, currentUser.UserId);
            FamilyDocument document;
            try
            {
                if (existing is null)
                {
                    document = new FamilyDocument(command.OwnerId, command.Type, storedName, kind.ContentType, command.Size, audit);
                    await documents.AddAsync(document);
                }
                else
                {
                    document = existing;
                    document.Replace(storedName, kind.ContentType, command.Size, audit);
                }
                await unitOfWork.SaveChangesAsync();
            }
            catch
            {
                // Not saved: do not leave an ID document on disk that no row points to
                files.Delete(storedName);
                throw;
            }

            if (oldName is not null) files.Delete(oldName);
            return FamilyDocumentDto.From(document);
        }
    }

    public record DeleteFamilyDocumentCommand(Guid DocumentId) : ICommand<bool>;

    public class DeleteFamilyDocumentCommandHandler(
        IFamilyDocumentRepository documents,
        IPrivateFileStorage files,
        IUnitOfWork unitOfWork) : ICommandHandler<DeleteFamilyDocumentCommand, bool>
    {
        public async Task<bool> Handle(DeleteFamilyDocumentCommand command, CancellationToken cancellationToken)
        {
            var document = await documents.GetByIdAsync(command.DocumentId);
            if (document is null) return false;

            documents.Remove(document);
            await unitOfWork.SaveChangesAsync();
            files.Delete(document.StoredName);
            return true;
        }
    }

    /// <summary>
    /// Removes the documents of deleted parents / students: RemoveAsync before SaveChanges (same transaction),
    /// then DeleteFiles with its result once the change is saved.
    /// </summary>
    public static class FamilyDocumentCleanup
    {
        public static async Task<List<string>> RemoveAsync(
            this IFamilyDocumentRepository documents, IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken)
        {
            if (ownerIds.Count == 0) return new List<string>();
            var found = await documents.GetByOwnersAsync(ownerIds, cancellationToken);
            foreach (var document in found) documents.Remove(document);
            return found.Select(d => d.StoredName).ToList();
        }

        public static void DeleteFiles(this IPrivateFileStorage files, IEnumerable<string> storedNames)
        {
            foreach (var name in storedNames) files.Delete(name);
        }
    }
}
