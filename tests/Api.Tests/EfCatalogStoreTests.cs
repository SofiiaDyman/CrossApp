using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

public sealed class EfCatalogStoreTests
{
    [Fact]
    public void PersistedProduct_IsReadableByANewContext()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using (var db = new AppDbContext(options))
            {
                db.Database.Migrate();
                var store = new EfCatalogStore(db);
                store.Add(Product.Create("P-PERSIST", "PERSIST-001", "Тест", "магніт", "шт", 17));
            }

            using (var db = new AppDbContext(options))
            {
                var store = new EfCatalogStore(db);
                var product = store.GetById("P-PERSIST");

                Assert.NotNull(product);
                Assert.Equal("PERSIST-001", product.Sku);
                Assert.Equal(17, product.Quantity);
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }
}
