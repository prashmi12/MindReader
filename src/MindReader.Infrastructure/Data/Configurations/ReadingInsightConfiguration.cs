using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MindReader.Domain.Entities;

namespace MindReader.Infrastructure.Data.Configurations;

public class ReadingInsightConfiguration : IEntityTypeConfiguration<ReadingInsight>
{
    public void Configure(EntityTypeBuilder<ReadingInsight> builder)
    {
        builder.HasKey(ri => ri.Id);

        builder.Property(ri => ri.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(ri => ri.Description)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(ri => ri.Type)
            .HasConversion<int>();

        builder.HasIndex(ri => ri.Type);
        builder.HasIndex(ri => ri.GeneratedAt);
    }
}
