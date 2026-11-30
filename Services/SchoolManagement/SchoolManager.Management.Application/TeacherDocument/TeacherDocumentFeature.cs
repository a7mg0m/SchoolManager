using BuildingBlocks;
using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>A teacher's document as the clients see it (OwnerId: the teacher; the file is read from {id}/file)</summary>
    public record TeacherDocumentDto(
        Guid Id, Guid OwnerId, TeacherDocumentType Type, string? Title, string ContentType, long Size, DateTime UploadedOn)
    {
        public static TeacherDocumentDto From(TeacherDocument d) =>
            new(d.Id, d.TeacherId, d.Type, d.Title, d.ContentType, d.Size, d.UploadedOn);
    }

    /// <summary>The national ID first, then the certificates from the oldest upload</summary>
    public record GetTeacherDocumentsQuery(Guid TeacherId) : IQuery<List<TeacherDocumentDto>>;

    public class GetTeacherDocumentsQueryHandler(ITeacherDocumentRepository documents)
        : IQueryHandler<GetTeacherDocumentsQuery, List<TeacherDocumentDto>>
    {
        public async Task<List<TeacherDocumentDto>> Handle(GetTeacherDocumentsQuery request, CancellationToken cancellationToken)
            => (await documents.GetByTeacherAsync(request.TeacherId, cancellationToken))
                .OrderBy(d => d.Type).ThenBy(d => d.UploadedOn).Select(TeacherDocumentDto.From).ToList();
    }

    /// <summary>Whether the document is this teacher's own</summary>
    public record IsTeachersDocumentQuery(Guid TeacherId, Guid DocumentId) : IQuery<bool>;

    public class IsTeachersDocumentQueryHandler(ITeacherDocumentRepository documents) : IQueryHandler<IsTeachersDocumentQuery, bool>
    {
        public async Task<bool> Handle(IsTeachersDocumentQuery request, CancellationToken cancellationToken)
            => (await documents.GetByIdAsync(request.DocumentId))?.TeacherId == request.TeacherId;
    }

    /// <summary>Opens the file (null when missing). The controller checks who is asking before sending this.</summary>
    public record OpenTeacherDocumentQuery(Guid DocumentId) : IQuery<FamilyDocumentFile?>;

    public class OpenTeacherDocumentQueryHandler(
        ITeacherDocumentRepository documents,
        IPrivateFileStorage files) : IQueryHandler<OpenTeacherDocumentQuery, FamilyDocumentFile?>
    {
        public async Task<FamilyDocumentFile?> Handle(OpenTeacherDocumentQuery request, CancellationToken cancellationToken)
        {
            var document = await documents.GetByIdAsync(request.DocumentId);
            if (document is null) return null;
            var content = files.OpenRead(document.StoredName);
            return content is null ? null : new FamilyDocumentFile(content, document.ContentType);
        }
    }

    /// <summary>
    /// National ID: added, or replaced (the old file is deleted). Certificate: always added, and needs a title.
    /// Content must be seekable.
    /// </summary>
    public record SaveTeacherDocumentCommand(Guid TeacherId, TeacherDocumentType Type, string? Title, long Size, Stream Content)
        : ICommand<TeacherDocumentDto>;

    public class SaveTeacherDocumentCommandHandler(
        ICurrentUserService currentUser,
        ITeacherRepository teachers,
        ITeacherDocumentRepository documents,
        IPrivateFileStorage files,
        IUnitOfWork unitOfWork) : ICommandHandler<SaveTeacherDocumentCommand, TeacherDocumentDto>
    {
        public async Task<TeacherDocumentDto> Handle(SaveTeacherDocumentCommand command, CancellationToken cancellationToken)
        {
            if (!Enum.IsDefined(command.Type)) throw new FamilyDocumentException("DocumentTypeInvalid");
            if (command.Size == 0) throw new FamilyDocumentException("FileRequired");
            if (command.Size > FamilyDocumentRules.MaxBytes) throw new FamilyDocumentException("FileTooLarge");

            string? title = null;
            if (command.Type == TeacherDocumentType.Certificate)
            {
                title = command.Title?.Trim();
                if (string.IsNullOrEmpty(title)) throw new FamilyDocumentException("TitleRequired");
                if (title.Length > TeacherDocument.MaxTitleLength) throw new FamilyDocumentException("TitleTooLong");
            }

            if (await teachers.GetByIdAsync(command.TeacherId) is null) throw new FamilyDocumentException("OwnerNotFound");

            var header = new byte[FamilyDocumentRules.HeaderLength];
            var read = await command.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
            var kind = FamilyDocumentRules.Detect(header.AsSpan(0, read), allowPdf: true)
                ?? throw new FamilyDocumentException("FileTypeNotAllowed");
            command.Content.Position = 0;

            var existing = command.Type == TeacherDocumentType.NationalId
                ? (await documents.GetByTeacherAsync(command.TeacherId, cancellationToken)).FirstOrDefault(d => d.Type == TeacherDocumentType.NationalId)
                : null;
            var oldName = existing?.StoredName;

            var storedName = await files.SaveAsync(command.Content, kind.Extension, cancellationToken);
            var audit = new AuditInfo(DateTime.Now, currentUser.UserId);
            TeacherDocument document;
            try
            {
                if (existing is null)
                {
                    document = new TeacherDocument(command.TeacherId, command.Type, title, storedName, kind.ContentType, command.Size, audit);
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
                // Not saved: do not leave a document on disk that no row points to
                files.Delete(storedName);
                throw;
            }

            if (oldName is not null) files.Delete(oldName);
            return TeacherDocumentDto.From(document);
        }
    }

    public record DeleteTeacherDocumentCommand(Guid DocumentId) : ICommand<bool>;

    public class DeleteTeacherDocumentCommandHandler(
        ITeacherDocumentRepository documents,
        IPrivateFileStorage files,
        IUnitOfWork unitOfWork) : ICommandHandler<DeleteTeacherDocumentCommand, bool>
    {
        public async Task<bool> Handle(DeleteTeacherDocumentCommand command, CancellationToken cancellationToken)
        {
            var document = await documents.GetByIdAsync(command.DocumentId);
            if (document is null) return false;

            documents.Remove(document);
            await unitOfWork.SaveChangesAsync();
            files.Delete(document.StoredName);
            return true;
        }
    }
}
