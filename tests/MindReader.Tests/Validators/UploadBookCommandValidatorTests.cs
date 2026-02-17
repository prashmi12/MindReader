using FluentAssertions;
using FluentValidation.TestHelper;
using MindReader.Application.Books.Commands.UploadBook;

namespace MindReader.Tests.Validators;

public class UploadBookCommandValidatorTests
{
    private readonly UploadBookCommandValidator _validator = new();

    private static UploadBookCommand CreateValidCommand(
        string fileName = "book.pdf",
        string contentType = "application/pdf",
        long fileSize = 1024 * 1024) // 1 MB
    {
        return new UploadBookCommand
        {
            Title = "The Alchemist",
            Author = "Paulo Coelho",
            FileName = fileName,
            ContentType = contentType,
            FileSizeBytes = fileSize,
            FileStream = new MemoryStream(new byte[100])
        };
    }

    // ─── Extension validation ───────────────────────────────────────

    [Theory]
    [InlineData("book.pdf")]
    [InlineData("book.epub")]
    [InlineData("BOOK.PDF")]
    [InlineData("BOOK.EPUB")]
    public void Should_Accept_Valid_File_Extensions(string fileName)
    {
        var command = CreateValidCommand(fileName: fileName);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(x => x.FileName);
    }

    [Theory]
    [InlineData("book.docx")]
    [InlineData("book.txt")]
    [InlineData("book.json")]
    [InlineData("book.doc")]
    [InlineData("book.xlsx")]
    [InlineData("book.zip")]
    [InlineData("book.exe")]
    public void Should_Reject_Invalid_File_Extensions(string fileName)
    {
        var command = CreateValidCommand(fileName: fileName);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.FileName)
            .WithErrorMessage("Only .pdf and .epub files are allowed.");
    }

    // ─── MIME type validation ───────────────────────────────────────

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("application/epub+zip")]
    public void Should_Accept_Valid_Content_Types(string contentType)
    {
        var command = CreateValidCommand(contentType: contentType);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(x => x.ContentType);
    }

    [Theory]
    [InlineData("application/json")]
    [InlineData("text/plain")]
    [InlineData("application/msword")]
    [InlineData("image/png")]
    public void Should_Reject_Invalid_Content_Types(string contentType)
    {
        var command = CreateValidCommand(contentType: contentType);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.ContentType)
            .WithErrorMessage("Only PDF and EPUB files are supported.");
    }

    // ─── File size validation ───────────────────────────────────────

    [Fact]
    public void Should_Accept_File_Under_20MB()
    {
        var command = CreateValidCommand(fileSize: 19 * 1024 * 1024); // 19 MB
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(x => x.FileSizeBytes);
    }

    [Fact]
    public void Should_Accept_File_Exactly_20MB()
    {
        var command = CreateValidCommand(fileSize: 20 * 1024 * 1024); // 20 MB
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(x => x.FileSizeBytes);
    }

    [Fact]
    public void Should_Reject_File_Over_20MB()
    {
        var command = CreateValidCommand(fileSize: 21 * 1024 * 1024); // 21 MB
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.FileSizeBytes)
            .WithErrorMessage("File size must not exceed 20 MB.");
    }

    [Fact]
    public void Should_Reject_Empty_File()
    {
        var command = CreateValidCommand(fileSize: 0);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.FileSizeBytes);
    }

    // ─── Required fields validation ─────────────────────────────────

    [Fact]
    public void Should_Reject_Empty_Title()
    {
        var command = CreateValidCommand() with { Title = "" };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Should_Reject_Empty_Author()
    {
        var command = CreateValidCommand() with { Author = "" };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Author);
    }

    [Fact]
    public void Should_Reject_Null_FileStream()
    {
        var command = CreateValidCommand() with { FileStream = null! };
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.FileStream);
    }

    // ─── Valid command should pass all rules ─────────────────────────

    [Fact]
    public void Should_Pass_For_Valid_PDF_Upload()
    {
        var command = CreateValidCommand();
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Pass_For_Valid_EPUB_Upload()
    {
        var command = CreateValidCommand(
            fileName: "novel.epub",
            contentType: "application/epub+zip");
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
