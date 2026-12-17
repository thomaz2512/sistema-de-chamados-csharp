namespace Chamados.Dominio;

// Analista: a pessoa do suporte que atende e encerra chamados.
// Mesmo padrão do Solicitante: construtor valida, "private set" protege os dados.
public class Analista
{
    public int Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;

    // Equipe é opcional (ex.: "Suporte N1", "Infraestrutura").
    public string? Equipe { get; private set; }

    // Um analista é responsável por vários chamados (relação 1 para N).
    public List<Chamado> Chamados { get; private set; } = new();

    // Construtor privado para o Entity Framework.
    private Analista()
    {
    }

    public Analista(string nome, string? equipe)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new RegraDeNegocioException(Mensagens.NomeDoAnalistaObrigatorio);
        }

        Nome = nome.Trim();
        // Texto vazio vira null: "sem equipe" fica de um jeito só no banco.
        Equipe = string.IsNullOrWhiteSpace(equipe) ? null : equipe.Trim();
    }
}
