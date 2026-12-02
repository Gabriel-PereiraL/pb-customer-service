using CustomerService;

namespace CustomerService.Tests;

public sealed class CustomerValidationTests
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("529.982.247-25")]
    public void Cpf_com_digitos_verificadores_corretos_e_aceito(string cpf)
        => Assert.True(CustomerValidation.IsValidCpf(cpf));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("11111111111")]
    [InlineData("00000000000")]
    [InlineData("52998224724")]
    [InlineData("5299822472a")]
    [InlineData("5299822472")]
    public void Cpf_invalido_e_rejeitado(string? cpf)
        => Assert.False(CustomerValidation.IsValidCpf(cpf));

    [Fact]
    public void Dados_ausentes_informam_todos_os_campos_obrigatorios()
    {
        var errors = CustomerValidation.Validate(new RegisterCustomer(null, null, null));
        Assert.Equal(3, errors.Count);
        Assert.Contains("nome", errors.Keys);
        Assert.Contains("cpf", errors.Keys);
        Assert.Contains("email", errors.Keys);
    }

    [Theory]
    [InlineData("sem-arroba")]
    [InlineData("nome@")]
    [InlineData("@example.test")]
    [InlineData("Nome <nome@example.test>")]
    [InlineData("nome@localhost")]
    public void Email_invalido_e_rejeitado(string email)
        => Assert.Contains("email", CustomerValidation.Validate(new RegisterCustomer("Cliente", "52998224725", email)).Keys);

    [Fact]
    public void Cadastro_valido_nao_tem_erros()
        => Assert.Empty(CustomerValidation.Validate(new RegisterCustomer("Cliente", "52998224725", "cliente@example.test")));

    [Fact]
    public void Nome_excessivamente_longo_e_rejeitado()
        => Assert.Contains("nome", CustomerValidation.Validate(new RegisterCustomer(new string('a', 201), "52998224725", "cliente@example.test")).Keys);

    [Fact]
    public void Normalizacao_remove_apenas_formatacao_do_cpf()
        => Assert.Equal("52998224725", CustomerValidation.NormalizeCpf("529.982.247-25"));
}
