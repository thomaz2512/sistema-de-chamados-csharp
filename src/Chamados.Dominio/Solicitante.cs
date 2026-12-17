namespace Chamados.Dominio;

// Classe: o "molde" que descreve como é um solicitante.
// Objeto: cada solicitante criado a partir do molde, com "new Solicitante(...)".
public class Solicitante
{
    // Propriedades: os dados do objeto.
    // "private set" deixa ler de fora, mas só a própria classe (e o Entity Framework) pode alterar.
    public int Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string Setor { get; private set; } = string.Empty;

    // Um solicitante tem vários chamados (relação 1 para N).
    public List<Chamado> Chamados { get; private set; } = new();

    // Construtor sem parâmetros e privado: só o Entity Framework usa,
    // para montar o objeto ao ler do banco (etapa 3).
    private Solicitante()
    {
    }

    // Construtor usado pelo nosso código: já valida os dados na criação.
    public Solicitante(string nome, string setor)
    {
        Alterar(nome, setor);
    }

    // Troca nome e setor (usado no PUT da API). A validação é a mesma da criação,
    // então a regra "nome obrigatório" fica num lugar só.
    public void Alterar(string nome, string setor)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new RegraDeNegocioException(Mensagens.NomeDoSolicitanteObrigatorio);
        }

        Nome = nome.Trim();
        Setor = setor?.Trim() ?? string.Empty;
    }
}
