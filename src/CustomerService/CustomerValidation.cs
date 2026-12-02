using System.Net.Mail;

namespace CustomerService;

public static class CustomerValidation
{
    public static string NormalizeCpf(string value) => value.Replace(".", "").Replace("-", "").Replace(" ", "");

    public static bool IsValidCpf(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var cpf = NormalizeCpf(value);
        if (cpf.Length != 11 || cpf.Any(c => c is < '0' or > '9') || cpf.All(c => c == cpf[0])) return false;
        for (var length = 9; length <= 10; length++)
        {
            var sum = 0;
            for (var i = 0; i < length; i++) sum += (cpf[i] - '0') * (length + 1 - i);
            var digit = (sum * 10 % 11) % 10;
            if (digit != cpf[length] - '0') return false;
        }
        return true;
    }

    public static Dictionary<string, string[]> Validate(RegisterCustomer input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.Nome) || input.Nome.Trim().Length > 200)
            errors["nome"] = ["Informe um nome com até 200 caracteres."];
        if (!IsValidCpf(input.Cpf)) errors["cpf"] = ["CPF inválido."];
        var email = input.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 254 || !MailAddress.TryCreate(email, out var parsed)
            || parsed.Address != email || !parsed.Host.Contains('.'))
            errors["email"] = ["E-mail inválido."];
        return errors;
    }
}
