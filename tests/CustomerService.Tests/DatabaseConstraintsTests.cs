using CustomerService;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CustomerService.Tests;

[Trait("Category", "Integration")]
public sealed class DatabaseConstraintsTests
{
    [Fact]
    public async Task Banco_rejeita_chave_de_negocio_duplicada_com_outro_id()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<CustomerDb>().UseSqlite(connection).Options;
        var key = Guid.NewGuid();
        var first = new Customer { Cpf = "52998224725", Nome = "Teste", Email = "teste@example.test" };
        var second = new Customer { Cpf = "52998224725", Nome = "Teste", Email = "teste@example.test" };
        Assert.NotEqual(first.Id, second.Id);
        await using (var db = new CustomerDb(options))
        {
            await db.Database.EnsureCreatedAsync();
            db.Add(first);
            await db.SaveChangesAsync();
        }
        await using (var db = new CustomerDb(options))
        {
            db.Add(second);
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal(2067, Assert.IsType<SqliteException>(exception.InnerException).SqliteExtendedErrorCode);
        }
        await using var check = new CustomerDb(options);
        Assert.Equal(1, await check.Set<Customer>().CountAsync());
    }
}
