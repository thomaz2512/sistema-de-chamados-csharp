namespace Chamados.Dominio;

// Tamanhos máximos dos textos. Ficam no domínio (e não na API ou na tela) porque
// três lugares usam os mesmos números: os DTOs da API, os ViewModels das telas
// e o AppDbContext (tamanho das colunas no banco). Uma fonte só evita divergência.
public static class Limites
{
    public const int TamanhoMaximoDoTitulo = 100;
    public const int TamanhoMaximoDaDescricao = 2000;
    public const int TamanhoMaximoDoNome = 100;
    public const int TamanhoMaximoDoSetor = 100;

    // Analista e projeto (o nome deles usa o mesmo TamanhoMaximoDoNome).
    public const int TamanhoMaximoDaEquipe = 100;
    public const int TamanhoMaximoDaDescricaoDoProjeto = 500;

    // Solução do chamado (texto escrito ao encerrar). O mínimo evita respostas vazias como "ok".
    public const int TamanhoMinimoDaSolucao = 10;
    public const int TamanhoMaximoDaSolucao = 2000;
}
