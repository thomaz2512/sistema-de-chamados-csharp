using Chamados.Dominio;
using Chamados.Web.Dados;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Testes;

// O domínio grava DateTime.Now ao abrir e ao encerrar, e não tem como mudar essas datas
// (de propósito). Para testar o SLA com datas do passado, usamos a mesma técnica do
// DadosDeExemplo: o EF troca o valor da propriedade (Entry(...).Property(...).CurrentValue).
// O banco SQLite em memória nem chega a ser aberto: só usamos o "acompanhamento" do EF.
public static class DatasDeTeste
{
    public static Chamado ChamadoCom(Prioridade prioridade, DateTime abertura, DateTime? encerramento = null)
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=:memory:").Options;
        using var banco = new AppDbContext(opcoes);
        var chamado = new Chamado("Chamado de teste", null, prioridade, solicitanteId: 1);
        if (encerramento is not null)
        {
            chamado.Encerrar("Solução de teste com texto suficiente.", analistaId: 1);
        }

        banco.Chamados.Add(chamado);
        banco.Entry(chamado).Property(c => c.DataAbertura).CurrentValue = abertura;
        if (encerramento is not null)
        {
            banco.Entry(chamado).Property(c => c.DataEncerramento).CurrentValue = encerramento;
        }

        return chamado;
    }
}
