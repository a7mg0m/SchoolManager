using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>The upload was refused; ErrorKey is translated by the client</summary>
    public class FamilyDocumentException(string errorKey) : Exception(errorKey)
    {
        public string ErrorKey { get; } = errorKey;
    }

    /// <summary>
    /// Pictures (JPG, PNG, WEBP) up to 10 MB; the ID and the birth certificate may also be a PDF.
    /// The type comes from the file's first bytes, never from its name or the type the client sent.
    /// </summary>
    public static class FamilyDocumentRules
    {
        public const long MaxBytes = 10 * 1024 * 1024;

        /// <summary>Request limit: the file plus the multipart envelope</summary>
        public const long MaxRequestBytes = MaxBytes + 64 * 1024;

        public const int HeaderLength = 12;

        /// <summary>Extension and content type of an allowed file; null when it is not allowed for this document</summary>
        public static (string Extension, string ContentType)? Detect(ReadOnlySpan<byte> h, FamilyDocumentType type)
            => Detect(h, allowPdf: type != FamilyDocumentType.PersonalImage);

        /// <summary>Extension and content type of a picture (or PDF, when allowed); null for anything else</summary>
        public static (string Extension, string ContentType)? Detect(ReadOnlySpan<byte> h, bool allowPdf)
        {
            if (h.StartsWith("%PDF"u8))
                return allowPdf ? (".pdf", "application/pdf") : null;
            if (h.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
                return (".jpg", "image/jpeg");
            if (h.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
                return (".png", "image/png");
            if (h.Length >= 12 && h.StartsWith("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8))
                return (".webp", "image/webp");
            return null;
        }
    }
}
