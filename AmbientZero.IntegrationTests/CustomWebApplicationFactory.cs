using AmbientZero.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;

namespace AmbientZero.Tests.Integration.Infrastructure;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // ── connection: pick whichever pattern you're using ──
    // (A) trust appsettings ("Filename=ambientZero.db" in CWD)
    private const string ConnectionString = "Filename=ambientZero.db";
    // (B) or your temp-path version — keep whatever you have working; it
    //     just needs to be reachable from CreateDbContext() below.

    /// <summary>
    /// JWT obtained once per factory instance so tests don't trip the
    /// "LoginLimit" rate limiter (5 per 5 min, one "unknown" bucket per
    /// factory since TestServer has no RemoteIpAddress).
    /// </summary>
    public string? CachedAdminToken { get; set; }

    public AmbientZeroContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AmbientZeroContext>()
            .UseSqlite(ConnectionString)
            .Options;
        return new AmbientZeroContext(options);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;

        SqliteConnection.ClearAllPools();

        // The app's connection string is "Filename=ambientZero.db", so the file
        // lives in the test runner's CWD. Delete the file the app actually
        // created — not the temp _databasePath that was never used.
        TryDelete("ambientZero.db");
        TryDelete("ambientZero.db-wal");
        TryDelete("ambientZero.db-shm");
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}