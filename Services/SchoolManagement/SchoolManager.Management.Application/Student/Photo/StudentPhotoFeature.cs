using BuildingBlocks.CQRS;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>
    /// HasImage false: the student has no personal image. HasImage true without a File: its file is missing.
    /// The caller disposes the file's Content.
    /// </summary>
    public record StudentPhoto(bool HasImage, FamilyDocumentFile? File);

    /// <summary>
    /// The photo printed on the insurance card: the student's personal image (family documents, uploaded on the
    /// parent's page). Null when there is no such student. The controller checks the permission.
    /// </summary>
    public record GetStudentPhotoQuery(Guid StudentId) : ICommand<StudentPhoto?>;

    public class GetStudentPhotoQueryHandler(
        IStudentRepository students,
        IFamilyDocumentRepository documents,
        IPrivateFileStorage files) : ICommandHandler<GetStudentPhotoQuery, StudentPhoto?>
    {
        public async Task<StudentPhoto?> Handle(GetStudentPhotoQuery request, CancellationToken cancellationToken)
        {
            if (await students.GetByIdAsync(request.StudentId) is null) return null;

            var image = (await documents.GetByOwnersAsync([request.StudentId], cancellationToken))
                .FirstOrDefault(d => d.Type == FamilyDocumentType.PersonalImage);
            if (image is null) return new StudentPhoto(false, null);

            var content = files.OpenRead(image.StoredName);
            return new StudentPhoto(true, content is null ? null : new FamilyDocumentFile(content, image.ContentType));
        }
    }
}
