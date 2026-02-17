using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MindReader.Domain.Entities;

namespace MindReader.Infrastructure.Data.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(b => b.Author)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(b => b.Description)
            .HasMaxLength(4000);

        builder.Property(b => b.CoverImageUrl)
            .HasMaxLength(2000);

        builder.Property(b => b.Genre)
            .HasMaxLength(200);

        builder.Property(b => b.Language)
            .HasMaxLength(10)
            .HasDefaultValue("en");

        builder.Property(b => b.OriginalFileName)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(b => b.FileType)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(b => b.BlobStoragePath)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(b => b.ContentHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(b => b.ProcessingStatus)
            .HasConversion<int>();

        builder.Property(b => b.ProcessingError)
            .HasMaxLength(4000);

        builder.HasIndex(b => b.Title);
        builder.HasIndex(b => b.Author);
        builder.HasIndex(b => b.ProcessingStatus);
        builder.HasIndex(b => b.ContentHash);
        builder.HasIndex(b => b.UploadedAt);
    }
}
