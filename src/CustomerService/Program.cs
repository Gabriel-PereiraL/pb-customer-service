using CustomerService;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var databasePath = builder.Configuration["Database:Path"] ?? "data/customers.db";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
builder.Services.AddDbContext<CustomerDb>(options => options.UseSqlite(new SqliteConnectionStringBuilder
    { DataSource = databasePath, DefaultTimeout = 5 }.ToString()));
builder.Services.AddSingleton<RabbitMq>();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) scope.ServiceProvider.GetRequiredService<CustomerDb>().Database.EnsureCreated();

app.MapPost("/api/v1/clientes", async Task<IResult> (RegisterCustomer input, CustomerDb db, RabbitMq rabbit,
    ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    var errors = CustomerValidation.Validate(input);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var cpf = CustomerValidation.NormalizeCpf(input.Cpf!);
    var customer = await db.Customers.SingleOrDefaultAsync(x => x.Cpf == cpf, cancellationToken);
    var created = customer is null;
    if (customer is null)
    {
        customer = new Customer { Nome = input.Nome!.Trim(), Cpf = cpf, Email = input.Email!.Trim() };
        db.Customers.Add(customer);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            db.ChangeTracker.Clear();
            customer = await db.Customers.SingleAsync(x => x.Cpf == cpf, cancellationToken);
            created = false;
        }
    }
    if (customer.Nome != input.Nome!.Trim() || !string.Equals(customer.Email, input.Email!.Trim(), StringComparison.OrdinalIgnoreCase))
        return Results.Conflict(new { erro = "CPF já cadastrado com dados diferentes." });
    try
    {
        await rabbit.PublishAsync("ClienteCadastrado", customer.Id,
            new ClienteCadastrado(customer.Id, 1, customer.Id, customer.CriadoEm), app.Lifetime.ApplicationStopping);
        logger.LogInformation("Evento do cliente {ClienteId} confirmado; requisição cancelada: {RequestAborted}",
            customer.Id, cancellationToken.IsCancellationRequested);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Cliente {ClienteId} persistido, mas publicação não confirmada", customer.Id);
        return Results.Problem(statusCode: 503, title: "Publicação não confirmada",
            detail: $"O cadastro {customer.Id} está salvo. Repita o POST com os mesmos dados para publicar novamente.");
    }
    return created ? Results.Created($"/api/v1/clientes/{customer.Id}", customer) : Results.Ok(customer);
});

app.MapGet("/api/v1/clientes/{id:guid}", async Task<IResult> (Guid id, CustomerDb db, CancellationToken cancellationToken) =>
    await db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken) is { } customer
        ? Results.Ok(customer) : Results.NotFound());
app.Run();
