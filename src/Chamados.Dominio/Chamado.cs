namespace Chamados.Dominio;

// Classe que representa um chamado de TI e guarda as regras dele.
// As regras ficam aqui dentro (e não espalhadas pela tela ou pela API),
// então valem para qualquer lugar que use um Chamado.
public class Chamado
{
    public int Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;

    // "string?" quer dizer que a descrição pode ficar vazia (null).
    public string? Descricao { get; private set; }
    public Prioridade Prioridade { get; private set; }
    public Situacao Situacao { get; private set; }
    public DateTime DataAbertura { get; private set; }

    // "DateTime?" pode ser null: o chamado só tem data de encerramento depois de encerrado.
    public DateTime? DataEncerramento { get; private set; }

    // O que o suporte fez para resolver (pedido do João: não basta só "Encerrado").
    // "string?": chamado aberto ainda não tem solução; e chamados encerrados antes
    // desta versão ficaram sem ela no banco (a tela avisa isso em Detalhes).
    public string? Solucao { get; private set; }

    // Chave do solicitante (vira a chave estrangeira no banco) e o objeto completo.
    public int SolicitanteId { get; private set; }
    public Solicitante? Solicitante { get; private set; }

    // Analista responsável: quem iniciou o atendimento ou encerrou o chamado.
    // "int?": chamados criados antes de existir o cadastro de analistas ficam sem ele (NULL).
    public int? AnalistaId { get; private set; }
    public Analista? Analista { get; private set; }

    // Projeto é opcional: nem todo chamado faz parte de um projeto.
    public int? ProjetoId { get; private set; }
    public Projeto? Projeto { get; private set; }

    // Propriedade calculada: não é gravada, só lê a Situacao.
    public bool EstaEncerrado => Situacao == Situacao.Encerrado;

    // Prazo do SLA: abertura + dias da prioridade (veja Sla.cs). Também é calculado, não vai para o banco.
    public DateTime PrazoSla => DataAbertura.AddDays(Sla.DiasDePrazo(Prioridade));

    // Construtor privado para o Entity Framework carregar o chamado do banco.
    private Chamado()
    {
    }

    // Cria um chamado a partir do Id de um solicitante que já existe (o caso da API).
    // projetoId é opcional: null = o chamado não faz parte de nenhum projeto.
    public Chamado(string titulo, string? descricao, Prioridade prioridade, int solicitanteId, int? projetoId = null)
    {
        if (solicitanteId <= 0)
        {
            throw new RegraDeNegocioException(Mensagens.SolicitanteObrigatorio);
        }

        DefinirDados(titulo, descricao, prioridade, projetoId);
        SolicitanteId = solicitanteId;
        Situacao = Situacao.Aberto;
        DataAbertura = DateTime.Now;
    }

    // Cria um chamado a partir do objeto Solicitante (útil em testes e no seed do banco).
    public Chamado(string titulo, string? descricao, Prioridade prioridade, Solicitante solicitante, int? projetoId = null)
    {
        if (solicitante is null)
        {
            throw new RegraDeNegocioException(Mensagens.SolicitanteObrigatorio);
        }

        DefinirDados(titulo, descricao, prioridade, projetoId);
        Solicitante = solicitante;
        SolicitanteId = solicitante.Id;
        Situacao = Situacao.Aberto;
        DataAbertura = DateTime.Now;
    }

    // Altera título, descrição, prioridade e projeto. Chamado encerrado não pode ser editado.
    // projetoId null tira o chamado do projeto (opção "Nenhum" na tela).
    public void Editar(string titulo, string? descricao, Prioridade prioridade, int? projetoId = null)
    {
        if (EstaEncerrado)
        {
            throw new RegraDeNegocioException(Mensagens.ChamadoEncerradoNaoPodeSerEditado);
        }

        DefinirDados(titulo, descricao, prioridade, projetoId);
    }

    // Muda de Aberto para EmAndamento e registra quem começou a atender.
    // O analista é obrigatório: sem ele, o painel não sabe quem está com o chamado.
    public void IniciarAtendimento(int analistaId)
    {
        if (EstaEncerrado)
        {
            throw new RegraDeNegocioException(Mensagens.ChamadoEncerradoNaoPodeSerEditado);
        }

        if (Situacao == Situacao.EmAndamento)
        {
            throw new RegraDeNegocioException(Mensagens.ChamadoJaEmAndamento);
        }

        ValidarAnalista(analistaId);
        Situacao = Situacao.EmAndamento;
        AnalistaId = analistaId;
    }

    // Encerra o chamado, grava a data de encerramento e a solução (o que foi feito).
    // Não dá para encerrar duas vezes: a primeira data e a primeira solução ficam valendo.
    // A solução é obrigatória e precisa ter um mínimo de texto, para não virar só "ok".
    // O analista que encerrou também é obrigatório e passa a ser o responsável pelo chamado
    // (pode ser outro, diferente de quem iniciou o atendimento).
    public void Encerrar(string solucao, int analistaId)
    {
        if (EstaEncerrado)
        {
            throw new RegraDeNegocioException(Mensagens.ChamadoJaEncerrado);
        }

        ValidarAnalista(analistaId);

        // "?.Trim()": tira espaços do começo e do fim; se vier null, continua null.
        var solucaoLimpa = solucao?.Trim();
        if (string.IsNullOrEmpty(solucaoLimpa))
        {
            throw new RegraDeNegocioException(Mensagens.SolucaoObrigatoria);
        }

        if (solucaoLimpa.Length < Limites.TamanhoMinimoDaSolucao)
        {
            throw new RegraDeNegocioException(Mensagens.SolucaoMuitoCurta);
        }

        if (solucaoLimpa.Length > Limites.TamanhoMaximoDaSolucao)
        {
            throw new RegraDeNegocioException(Mensagens.SolucaoMuitoLonga);
        }

        Situacao = Situacao.Encerrado;
        DataEncerramento = DateTime.Now;
        Solucao = solucaoLimpa;
        AnalistaId = analistaId;
    }

    // Quantos dias o chamado está (ou ficou) aberto, contando dias do calendário.
    // Aberto ou em andamento: da abertura até "hoje". Encerrado: da abertura até o encerramento.
    // "hoje" vem como parâmetro (e não DateTime.Now aqui dentro) para o teste escolher a data.
    // Abertura no futuro (relógio errado ou dado digitado no banco): devolve 0 em vez de
    // lançar exceção. Antes a exceção derrubava a lista inteira com erro 500 por causa de um chamado só.
    public int DiasEmAberto(DateTime hoje)
    {
        var fim = DataEncerramento ?? hoje;
        if (fim.Date < DataAbertura.Date)
        {
            return 0;
        }

        return (fim.Date - DataAbertura.Date).Days;
    }

    // Situação do SLA em um momento ("agora" vem de fora, pelo mesmo motivo do DiasEmAberto).
    // Encerrado: compara a data de encerramento com o prazo. Exatamente no prazo conta como no prazo.
    // Não encerrado: passou do prazo = atrasado; faltam menos de 24 h = vence em breve.
    // Abertura no futuro não lança exceção: o prazo também fica no futuro, então "dentro do prazo".
    public SituacaoDoSla SituacaoSla(DateTime agora)
    {
        if (DataEncerramento is DateTime encerramento)
        {
            return encerramento <= PrazoSla ? SituacaoDoSla.CumpridoNoPrazo : SituacaoDoSla.CumpridoComAtraso;
        }

        if (agora > PrazoSla)
        {
            return SituacaoDoSla.Atrasado;
        }

        if (PrazoSla - agora < TimeSpan.FromHours(Sla.HorasParaVencerEmBreve))
        {
            return SituacaoDoSla.VenceEmBreve;
        }

        return SituacaoDoSla.DentroDoPrazo;
    }

    // Quanto passou do prazo (zero se não passou). Encerrado: até o encerramento; senão, até "agora".
    public TimeSpan Atraso(DateTime agora)
    {
        var fim = DataEncerramento ?? agora;
        return fim > PrazoSla ? fim - PrazoSla : TimeSpan.Zero;
    }

    // Tempo entre abertura e encerramento. null enquanto o chamado não foi encerrado.
    public TimeSpan? TempoDeResolucao => DataEncerramento - DataAbertura;

    // Validação usada na criação e na edição, para a regra do título ficar num lugar só.
    private void DefinirDados(string titulo, string? descricao, Prioridade prioridade, int? projetoId)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new RegraDeNegocioException(Mensagens.TituloObrigatorio);
        }

        Titulo = titulo.Trim();
        Descricao = descricao?.Trim();
        Prioridade = prioridade;

        // O projeto é opcional, mas, se vier, precisa ser um Id possível (maior que zero).
        // Se ele existe mesmo no banco, quem confere é a API ou a tela, que têm acesso ao banco.
        if (projetoId is <= 0)
        {
            throw new RegraDeNegocioException(Mensagens.ProjetoInvalido);
        }

        ProjetoId = projetoId;
    }

    private static void ValidarAnalista(int analistaId)
    {
        if (analistaId <= 0)
        {
            throw new RegraDeNegocioException(Mensagens.AnalistaObrigatorio);
        }
    }
}
