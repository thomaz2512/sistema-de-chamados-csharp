namespace Chamados.Dominio;

// Enum: um tipo com uma lista fechada de valores possíveis.
// Evita "números mágicos" ou textos soltos como "alta" e "ALTA".
// Por baixo, cada valor é um número: Baixa = 0, Media = 1, Alta = 2.
public enum Prioridade
{
    Baixa,
    Media,
    Alta
}
