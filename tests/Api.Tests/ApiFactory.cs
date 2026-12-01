using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

    public ApiFactory() =>
        Environment.SetEnvironmentVariable("ConnectionStrings__AppDb", $"Data Source={_db}");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { File.Delete(_db); } catch { /* Temp database cleanup is best-effort. */ }
    }
}
