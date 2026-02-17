using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MindReader.Domain.Entities;

namespace MindReader.Infrastructure.Data.Configurations;

public class HighlightConfiguration : IEntityTypeConfiguration<Highlight>
{
    public void Configure(EntityTypeBuilder<Highlight> builder)
    {
        builder.HasKey(h => h.Id);

        builder.Property(h => h.Text)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(h => h.Color)
            .HasMaxLength(50)
            .HasDefaultValue("yellow");

        builder.Property(h => h.UserNote)
            .HasMaxLength(2000);

        builder.HasOne(h => h.Book)
            .WithMany(b => b.Highlights)
            .HasForeignKey(h => h.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(h => h.BookId);
    }
}
