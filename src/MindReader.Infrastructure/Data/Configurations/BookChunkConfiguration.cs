using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MindReader.Domain.Entities;

namespace MindReader.Infrastructure.Data.Configurations;

public class BookChunkConfiguration : IEntityTypeConfiguration<BookChunk>
{
    public void Configure(EntityTypeBuilder<BookChunk> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Content)
            .IsRequired();

        builder.Property(c => c.ChapterTitle)
            .HasMaxLength(500);

        builder.HasOne(c => c.Book)
            .WithMany(b => b.Chunks)
            .HasForeignKey(c => c.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => c.BookId);
        builder.HasIndex(c => new { c.BookId, c.ChunkIndex }).IsUnique();
    }
}
