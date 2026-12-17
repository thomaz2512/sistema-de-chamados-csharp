using Chamados.Dominio;

namespace Chamados.Web.ViewModels;

// Dados da página /Painel (o "dashboard" para a reunião semanal).
// O controller (PainelController) faz as contas; a view só mostra.
public class PainelDeChamados
{
    // Período escolhido (7, 30 ou 90 dias) e o intervalo que ele representa.
    public int Dias { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime GeradoEm { get; set; }
    public IReadOnlyList<int> PeriodosPermitidos { get; set; } = Array.Empty<int>();

    // (a) Cartões com os números principais.
    public int AbertosAgora { get; set; }
    public int EmAndamentoAgora { get; set; }
    public int AbertosNoPeriodo { get; set; }
    public int EncerradosNoPeriodo { get; set; }
    public int EncerradosNoPrazoNoPeriodo { get; set; }
    public int AtrasadosAgora { get; set; }
    public int VencemEm24Horas { get; set; }

    // (b) a (f): tabelas e barras.
    public List<SlaDaPrioridade> SlaPorPrioridade { get; set; } = new();
    public List<LinhaDoAnalista> Analistas { get; set; } = new();
    public List<LinhaDoProjeto> Projetos { get; set; } = new();
    public List<ChamadoParaDiscutir> ParaDiscutir { get; set; } = new();
    public List<LinhaDoSetor> AbertosPorSetor { get; set; } = new();

    // Largura de uma barra em % (0 a 100), sempre número inteiro:
    // assim o CSS recebe "45%" e não "45,5%" (vírgula, que o CSS não entende).
    public static int LarguraDaBarra(int parte, int total) =>
        total == 0 ? 0 : (int)Math.Round(100.0 * parte / total);
}

public record SlaDaPrioridade(Prioridade Prioridade, int DiasDePrazo, int Encerrados, int NoPrazo, int AtrasadosAbertos);

// TempoMedioEmDias é null quando o analista não encerrou nada no período (não há média).
public record LinhaDoAnalista(string Nome, string? Equipe, int Encerrados, int NoPrazo, double? TempoMedioEmDias, int EmAtendimento);

public record LinhaDoProjeto(int Id, string Nome, int Abertos, int Encerrados, int Atrasados)
{
    public int Total => Abertos + Encerrados;
}

public record ChamadoParaDiscutir(Chamado Chamado, SituacaoDoSla SituacaoSla, double DiasDeAtraso);

public record LinhaDoSetor(string Setor, int Abertos);
