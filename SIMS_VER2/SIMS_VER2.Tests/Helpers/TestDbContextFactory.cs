using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;

namespace SIMS_VER2.Tests.Helpers
{
    /// <summary>
    /// Factory class to create in-memory database context for testing
    /// </summary>
    public static class TestDbContextFactory
    {
        /// <summary>
        /// Creates a new in-memory database context for testing
        /// </summary>
        public static ApplicationDbContext Create()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        /// <summary>
        /// Creates a new in-memory database context with a specific name
        /// </summary>
        public static ApplicationDbContext Create(string databaseName)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: databaseName)
                .Options;

            return new ApplicationDbContext(options);
        }
    }
}

