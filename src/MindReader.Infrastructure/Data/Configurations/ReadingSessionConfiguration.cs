using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MindReader.Domain.Entities;

namespace MindReader.Infrastructure.Data.Configurations;

public class ReadingSessionConfiguration : IEntityTypeConfiguration<ReadingSession>
{
    public void Configure(EntityTypeBuilder<ReadingSession> builder)
    {
        builder.HasKey(rs => rs.Id);

        builder.HasOne(rs => rs.Book)
            .WithMany(b => b.ReadingSessions)
            .HasForeignKey(rs => rs.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(rs => rs.BookId);
        builder.HasIndex(rs => rs.StartTime);
    }
}
