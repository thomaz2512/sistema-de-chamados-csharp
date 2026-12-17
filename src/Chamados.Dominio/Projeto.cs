namespace Chamados.Dominio;

// Projeto: um conjunto de chamados ligados a uma mesma iniciativa
// (ex.: "Troca de impressoras"). O chamado pode ou não fazer parte de um projeto.
//
// Situação do projeto: escolhemos um bool Ativo em vez de um enum próprio,
// porque só existem dois estados (ativo ou concluído). Se um dia surgir um terceiro
// (ex.: "Pausado"), aí vale trocar por um enum, como o Situacao do chamado.
public class Projeto
{
    public int Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string? Descricao { get; private set; }

    // true = ativo (aparece para escolher no chamado); false = concluído.
    public bool Ativo { get; private set; }

    public List<Chamado> Chamados { get; private set; } = new();

    private Projeto()
    {
    }

    // Todo projeto nasce ativo.
    public Projeto(string nome, string? descricao)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new RegraDeNegocioException(Mensagens.NomeDoProjetoObrigatorio);
        }

        Nome = nome.Trim();
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Ativo = true;
    }

    // Marca como concluído (false) ou reativa (true).
    public void DefinirAtivo(bool ativo)
    {
        Ativo = ativo;
    }
}
