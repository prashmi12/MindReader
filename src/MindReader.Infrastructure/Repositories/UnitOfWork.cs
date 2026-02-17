using MindReader.Domain.Interfaces;
using MindReader.Infrastructure.Data;

namespace MindReader.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly MindReaderDbContext _context;

    public UnitOfWork(MindReaderDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return await _context.SaveChangesAsync(ct);
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
