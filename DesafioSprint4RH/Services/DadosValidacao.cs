using System.Text.RegularExpressions;

namespace Sprint4RH.Services
{
    // Regras de formato dos dados pessoais: campos de texto só com letras, campos numéricos só com números
    public static class DadosValidacao
    {
        // Letras (com acento), espaço, apóstrofo e hífen. Ex.: "Maria D'Ávila", "Pré-Venda"
        public const string ApenasLetras = @"^[\p{L}\s'\-]+$";

        public static string SomenteDigitos(string? valor) =>
            new string((valor ?? string.Empty).Where(char.IsDigit).ToArray());

        // CPF: exatamente 11 números, gravado no formato 000.000.000-00
        public static string FormatarCpf(string? cpf)
        {
            var d = SomenteDigitos(cpf);
            if (d.Length != 11)
                throw new InvalidOperationException("O CPF deve ter exatamente 11 números.");

            return $"{d[..3]}.{d[3..6]}.{d[6..9]}-{d[9..]}";
        }

        // Telefone (opcional): DDD + número, 10 ou 11 números. Ex.: (71) 99999-0000
        public static string FormatarTelefone(string? telefone)
        {
            var d = SomenteDigitos(telefone);
            if (d.Length == 0) return string.Empty;
            if (d.Length is not (10 or 11))
                throw new InvalidOperationException("O telefone deve ter DDD + número (10 ou 11 números).");

            return d.Length == 11
                ? $"({d[..2]}) {d[2..7]}-{d[7..]}"
                : $"({d[..2]}) {d[2..6]}-{d[6..]}";
        }

        // CEP (opcional): 8 números, gravado como 00000-000
        public static string FormatarCep(string? cep)
        {
            var d = SomenteDigitos(cep);
            if (d.Length == 0) return string.Empty;
            if (d.Length != 8)
                throw new InvalidOperationException("O CEP deve ter 8 números.");

            return $"{d[..5]}-{d[5..]}";
        }

        // Texto livre que deve conter só letras (nome, cargo, área, cidade)
        public static string ExigirLetras(string? valor, string campo, bool obrigatorio = true)
        {
            var texto = Regex.Replace((valor ?? string.Empty).Trim(), @"\s+", " ");
            if (texto.Length == 0)
            {
                if (obrigatorio) throw new InvalidOperationException($"Informe o campo {campo}.");
                return texto;
            }

            if (!Regex.IsMatch(texto, ApenasLetras))
                throw new InvalidOperationException($"O campo {campo} aceita apenas letras.");

            return texto;
        }
    }
}
