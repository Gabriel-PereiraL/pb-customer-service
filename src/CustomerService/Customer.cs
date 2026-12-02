namespace CustomerService;

public sealed class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nome { get; set; } = "";
    public string Cpf { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;
}

public sealed record RegisterCustomer(string? Nome, string? Cpf, string? Email);
public sealed record ClienteCadastrado(Guid EventId, int Version, Guid ClienteId, DateTimeOffset OccurredAt);
