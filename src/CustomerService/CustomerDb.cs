using Microsoft.EntityFrameworkCore;

namespace CustomerService;

public sealed class CustomerDb(DbContextOptions<CustomerDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.Entity<Customer>().HasIndex(customer => customer.Cpf).IsUnique();
}
