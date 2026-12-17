using System.ComponentModel.DataAnnotations;

namespace Chamados.Web;

// Valida um texto que deve ser o nome de um valor do enum (ex.: "Alta" ou "alta").
// Usa a mesma regra do LeitorDeEnum: recusa números como "2".
// O [EnumDataType] padrão aceitava "2" e diferenciava maiúsculas, por isso foi trocado.
// Usado pelos DTOs da API e pelo ViewModel das telas, para as duas aceitarem o mesmo.
public class NomeDoEnumAttribute<TEnum> : ValidationAttribute where TEnum : struct, Enum
{
    // null passa: quem obriga o campo é o [Required].
    public override bool IsValid(object? value) =>
        value is null || LeitorDeEnum.TentarLer<TEnum>(value as string, out _);
}
