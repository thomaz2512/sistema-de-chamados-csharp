using Chamados.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Chamados.Web.Dados;

// DbContext: a "porta" do Entity Framework Core para o banco.
// Ele abre a conexão, traduz LINQ em SQL e acompanha os objetos alterados
// para gravar tudo de uma vez no SaveChanges (lembra o Eloquent do Laravel,
// mas aqui as tabelas ficam descritas em C#).
//
// Com SQL Server, só mudaria a configuração no Program.cs: pacote
// Microsoft.EntityFrameworkCore.SqlServer, UseSqlServer(...) no lugar de UseSqlite(...)
// e uma connection string como "Server=...;Database=Chamados;Trusted_Connection=True;".
// As migrations teriam de ser geradas de novo, porque os tipos das colunas mudam.
public class AppDbContext : DbContext
{
    // Tamanho máximo das colunas de texto que guardam os enums ("EmAndamento" tem 11 letras).
    private const int TamanhoMaximoDoEnum = 20;

    public AppDbContext(DbContextOptions<AppDbContext> opcoes) : base(opcoes)
    {
    }

    // DbSet: representa uma tabela. Consultar o DbSet vira um SELECT na tabela.
    public DbSet<Chamado> Chamados => Set<Chamado>();
    public DbSet<Solicitante> Solicitantes => Set<Solicitante>();
    public DbSet<Analista> Analistas => Set<Analista>();
    public DbSet<Projeto> Projetos => Set<Projeto>();

    // SQL puro com parâmetro (exemplo usado pela rota GET api/chamados/por-situacao/{situacao}).
    //
    // SQL injection: quando o texto digitado pelo usuário é colado dentro do SQL,
    // ele pode mudar o comando. Ex.: situacao = "Aberto' OR '1'='1" viraria
    //   SELECT * FROM Chamados WHERE Situacao = 'Aberto' OR '1'='1'   -> devolve tudo.
    //
    // FromSql com $"..." (interpolação) NÃO cola o valor no texto: o EF troca {situacao}
    // por um parâmetro (@p0) e manda o valor separado. O banco trata o valor só como dado.
    // Já FromSqlRaw("... = '" + situacao + "'") concatena o texto e fica vulnerável.
    public IQueryable<Chamado> ChamadosPorSituacao(string situacao)
    {
        return Chamados.FromSql($"SELECT * FROM Chamados WHERE Situacao = {situacao}");
    }

    // Aqui descrevemos as tabelas: tamanhos, relações e dados iniciais.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Solicitante>(solicitante =>
        {
            solicitante.Property(s => s.Nome).HasMaxLength(Limites.TamanhoMaximoDoNome).IsRequired();
            solicitante.Property(s => s.Setor).HasMaxLength(Limites.TamanhoMaximoDoSetor).IsRequired();

            // Relação 1:N: um solicitante tem muitos chamados; cada chamado tem um solicitante.
            // A chave estrangeira é Chamado.SolicitanteId.
            // Restrict: o banco não deixa apagar um solicitante que ainda tem chamados.
            solicitante.HasMany(s => s.Chamados)
                .WithOne(c => c.Solicitante)
                .HasForeignKey(c => c.SolicitanteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Analista>(analista =>
        {
            analista.Property(a => a.Nome).HasMaxLength(Limites.TamanhoMaximoDoNome).IsRequired();
            analista.Property(a => a.Equipe).HasMaxLength(Limites.TamanhoMaximoDaEquipe);

            // Relação 1:N opcional: Chamado.AnalistaId é "int?", então a coluna aceita NULL
            // (chamados antigos não têm analista). Restrict: não deixa apagar analista com chamados.
            analista.HasMany(a => a.Chamados)
                .WithOne(c => c.Analista)
                .HasForeignKey(c => c.AnalistaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Projeto>(projeto =>
        {
            projeto.Property(p => p.Nome).HasMaxLength(Limites.TamanhoMaximoDoNome).IsRequired();
            projeto.Property(p => p.Descricao).HasMaxLength(Limites.TamanhoMaximoDaDescricaoDoProjeto);

            // Mesmo esquema: chamado sem projeto fica com ProjetoId NULL.
            projeto.HasMany(p => p.Chamados)
                .WithOne(c => c.Projeto)
                .HasForeignKey(c => c.ProjetoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Chamado>(chamado =>
        {
            // PrazoSla e TempoDeResolucao são calculados (só têm "get"), então o EF já não cria colunas
            // para eles. Ignore deixa isso explícito para quem lê.
            chamado.Ignore(c => c.PrazoSla);
            chamado.Ignore(c => c.TempoDeResolucao);

            chamado.Property(c => c.Titulo).HasMaxLength(Limites.TamanhoMaximoDoTitulo).IsRequired();
            chamado.Property(c => c.Descricao).HasMaxLength(Limites.TamanhoMaximoDaDescricao);
            // Sem IsRequired(): a coluna aceita NULL, porque chamado aberto ainda não tem solução
            // e os encerrados antes desta versão ficaram sem ela. A obrigação é do domínio (Encerrar).
            chamado.Property(c => c.Solucao).HasMaxLength(Limites.TamanhoMaximoDaSolucao);

            // HasConversion<string>(): grava o enum como texto ("Alta") em vez de número (2).
            // Fica mais fácil ler o banco e escrever SQL à mão.
            chamado.Property(c => c.Prioridade).HasConversion<string>().HasMaxLength(TamanhoMaximoDoEnum);
            chamado.Property(c => c.Situacao).HasConversion<string>().HasMaxLength(TamanhoMaximoDoEnum);
        });

        DadosIniciais.Configurar(modelBuilder);
    }
}
