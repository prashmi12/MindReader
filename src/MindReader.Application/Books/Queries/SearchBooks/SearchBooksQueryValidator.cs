using FluentValidation;

namespace MindReader.Application.Books.Queries.SearchBooks;

public class SearchBooksQueryValidator : AbstractValidator<SearchBooksQuery>
{
    public SearchBooksQueryValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty().WithMessage("Search query cannot be empty.")
            .MaximumLength(1000).WithMessage("Search query cannot exceed 1000 characters.");

        RuleFor(x => x.TopK)
            .InclusiveBetween(1, 50).WithMessage("TopK must be between 1 and 50.");
    }
}
