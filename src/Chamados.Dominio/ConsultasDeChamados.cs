namespace Chamados.Dominio;

// LINQ: um jeito de consultar listas em C# parecido com SQL.
// Where filtra (como WHERE), GroupBy agrupa (como GROUP BY), Count conta.
// "static" quer dizer que usamos os métodos direto, sem criar objeto:
// ConsultasDeChamados.FiltrarPorSituacao(lista, Situacao.Aberto).
public static class ConsultasDeChamados
{
    // Equivale a: SELECT * FROM Chamados WHERE Situacao = @situacao
    // "c => c.Situacao == situacao" é uma lambda: uma função curta que,
    // para cada chamado c, diz se ele entra no resultado.
    public static List<Chamado> FiltrarPorSituacao(IEnumerable<Chamado> chamados, Situacao situacao)
    {
        return chamados
            .Where(c => c.Situacao == situacao)
            .ToList();
    }

    // Equivale a: SELECT Prioridade, COUNT(*) FROM Chamados GROUP BY Prioridade
    // O resultado é um dicionário: prioridade -> quantidade de chamados.
    // Prioridades sem nenhum chamado não aparecem (igual ao GROUP BY do SQL).
    public static Dictionary<Prioridade, int> ContarPorPrioridade(IEnumerable<Chamado> chamados)
    {
        return chamados
            .GroupBy(c => c.Prioridade)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Count());
    }
}
