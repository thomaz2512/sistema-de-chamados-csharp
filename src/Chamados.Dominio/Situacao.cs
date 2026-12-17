namespace Chamados.Dominio;

// Enum com as situações possíveis de um chamado.
// Todo chamado nasce Aberto, pode passar para EmAndamento e termina Encerrado.
public enum Situacao
{
    Aberto,
    EmAndamento,
    Encerrado
}
