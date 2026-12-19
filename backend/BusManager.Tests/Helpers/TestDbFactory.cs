using System;
using BusManager.Application.Common.Interfaces;
using BusManager.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BusManager.Tests.Helpers
{
    /// <summary>
    /// Holds a real, temporary SQLite database in RAM for a single test.
    /// Every test creates one with `using var db = TestDbFactory.Create();`
    /// so tests never share data or affect each other.
    /// </summary>
    public sealed class TestDb : IDisposable
    {
        private readonly SqliteConnection _connection;

        public ApplicationDbContext Context { get; }
        public IUnitOfWork UnitOfWork { get; }

        public TestDb()
        {
            // "DataSource=:memory:" creates a private SQLite database in memory.
            // Keeping the connection open keeps the database alive until Dispose().
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;

            Context = new ApplicationDbContext(options);
            Context.Database.EnsureCreated();

            UnitOfWork = new UnitOfWork(Context);
        }

        /// <summary>
        /// Clears EF Core's in-memory change tracker cache.
        /// Calling this after seeding or before reading in Assert makes the test behave
        /// like a fresh HTTP request and proves our assertions read real database rows.
        /// </summary>
        public void ClearTracker()
        {
            Context.ChangeTracker.Clear();
        }

        public void Dispose()
        {
            Context.Dispose();
            _connection.Dispose();
        }
    }

    public static class TestDbFactory
    {
        public static TestDb Create() => new TestDb();
    }
}
