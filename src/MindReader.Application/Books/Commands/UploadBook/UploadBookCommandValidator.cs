using FluentValidation;

namespace MindReader.Application.Books.Commands.UploadBook;

public class UploadBookCommandValidator : AbstractValidator<UploadBookCommand>
{
    private static readonly string[] AllowedContentTypes =
    [
        "application/pdf",
        "application/epub+zip"
    ];

    private static readonly string[] AllowedExtensions = [".pdf", ".epub"];

    private const long MaxFileSizeBytes = 20 * 1024 * 1024; // 20 MB

    public UploadBookCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(500).WithMessage("Title must not exceed 500 characters.");

        RuleFor(x => x.Author)
            .NotEmpty().WithMessage("Author is required.")
            .MaximumLength(300).WithMessage("Author must not exceed 300 characters.");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required.")
            .Must(HaveValidExtension).WithMessage("Only .pdf and .epub files are allowed.");

        RuleFor(x => x.ContentType)
            .NotEmpty().WithMessage("Content type is required.")
            .Must(type => AllowedContentTypes.Contains(type))
            .WithMessage("Only PDF and EPUB files are supported.");

        RuleFor(x => x.FileSizeBytes)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(MaxFileSizeBytes).WithMessage("File size must not exceed 20 MB.");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File stream is required.");

        RuleFor(x => x.Description)
            .MaximumLength(4000).When(x => x.Description is not null);

        RuleFor(x => x.Genre)
            .MaximumLength(200).When(x => x.Genre is not null);

        RuleFor(x => x.Language)
            .MaximumLength(10).When(x => x.Language is not null);
    }

    private static bool HaveValidExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
        return AllowedExtensions.Contains(extension);
    }
}
