namespace Chamados.Web;

// Converte um texto ("Alta", "emandamento") no valor do enum, com uma regra só
// para a API e para as telas:
// - aceita só o NOME do valor, sem diferenciar maiúsculas de minúsculas;
// - recusa números ("2"), que o Enum.TryParse aceitaria e gravaria como Alta sem aviso.
public static class LeitorDeEnum
{
    public static bool TentarLer<TEnum>(string? texto, out TEnum valor) where TEnum : struct, Enum
    {
        valor = default;
        var nome = Enum.GetNames<TEnum>()
            .FirstOrDefault(n => string.Equals(n, texto, StringComparison.OrdinalIgnoreCase));
        if (nome is null)
        {
            return false;
        }

        valor = Enum.Parse<TEnum>(nome);
        return true;
    }
}
