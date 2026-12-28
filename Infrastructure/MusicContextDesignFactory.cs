using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace MuzikKursu.Infrastructure;
public sealed class MusicContextDesignFactory : IDesignTimeDbContextFactory<MusicContext>
{
    public MusicContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MusicContext>().UseSqlite("Data Source=design-only.db").Options;
        return new MusicContext(options);
    }
}
