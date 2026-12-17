-- Consultas de estudo sobre o banco src/Chamados.Web/chamados.db (SQLite).
-- Tabelas criadas pela migration Inicial (src/Chamados.Web/Migrations):
--   Solicitantes (Id, Nome, Setor)
--   Chamados (Id, Titulo, Descricao, Prioridade, Situacao, DataAbertura, DataEncerramento, SolicitanteId)
--   A migration AdicionaSolucaoNoChamado acrescentou Chamados.Solucao (o que foi feito ao encerrar).
-- Prioridade e Situacao são gravadas como texto ('Alta', 'Encerrado').
-- Chamados.SolicitanteId é a chave estrangeira que aponta para Solicitantes.Id (relação 1:N).
--
-- Aqui os valores estão escritos à mão porque é só estudo. No código C#, um valor que vem
-- do usuário sempre vai como parâmetro (veja AppDbContext.ChamadosPorSituacao).

-- 1) SELECT: lista todos os chamados, só com as colunas que interessam, do mais novo para o mais antigo.
SELECT Id, Titulo, Prioridade, Situacao, DataAbertura
FROM Chamados
ORDER BY DataAbertura DESC;

-- 2) WHERE: só os chamados que ainda não foram encerrados.
--    "<>" quer dizer "diferente de".
SELECT Id, Titulo, Situacao
FROM Chamados
WHERE Situacao <> 'Encerrado';

-- 3) GROUP BY: quantos chamados existem em cada prioridade.
--    O GROUP BY junta as linhas com a mesma Prioridade e o COUNT(*) conta quantas há em cada grupo.
--    Prioridades sem nenhum chamado não aparecem.
SELECT Prioridade, COUNT(*) AS Quantidade
FROM Chamados
GROUP BY Prioridade
ORDER BY Quantidade DESC;

-- 4) INNER JOIN: cada chamado com o nome e o setor de quem abriu.
--    INNER JOIN só traz as linhas que têm par nas duas tabelas.
--    Por isso a Marina Alves (que não tem chamados) NÃO aparece aqui.
SELECT c.Id, c.Titulo, s.Nome AS Solicitante, s.Setor
FROM Chamados c
INNER JOIN Solicitantes s ON s.Id = c.SolicitanteId
ORDER BY c.Id;

-- 5) LEFT JOIN: todos os solicitantes, com a quantidade de chamados de cada um.
--    LEFT JOIN traz TODAS as linhas da tabela da esquerda (Solicitantes), mesmo sem par.
--    Quando não há chamado, as colunas de Chamados vêm NULL; COUNT(c.Id) não conta NULL,
--    então a Marina Alves aparece com 0. Com INNER JOIN ela sumiria.
SELECT s.Nome, s.Setor, COUNT(c.Id) AS QuantidadeDeChamados
FROM Solicitantes s
LEFT JOIN Chamados c ON c.SolicitanteId = s.Id
GROUP BY s.Id, s.Nome, s.Setor
ORDER BY s.Nome;

-- 6) LEFT JOIN + WHERE ... IS NULL: só os solicitantes que nunca abriram chamado.
SELECT s.Nome, s.Setor
FROM Solicitantes s
LEFT JOIN Chamados c ON c.SolicitanteId = s.Id
WHERE c.Id IS NULL;

-- 7) Chamados encerrados com a solução registrada (o que foi feito para resolver).
--    COALESCE troca o NULL por um texto: chamados encerrados antes da coluna Solucao
--    existir ficaram sem ela.
SELECT Id, Titulo, DataEncerramento,
       COALESCE(Solucao, '(sem registro de solução)') AS Solucao
FROM Chamados
WHERE Situacao = 'Encerrado'
ORDER BY DataEncerramento DESC;

-- ---------- Consultas de estudo para o painel (/Painel) ----------
-- Para ter dados: dotnet run --project src/Chamados.Web -- --carregar-exemplos
-- Os valores fixos abaixo ('Encerrado', '-7 days') são de estudo; no C# eles viram parâmetros.

-- 8) LEFT JOIN + GROUP BY: chamados encerrados por analista, incluindo quem não encerrou nenhum.
--    A condição da situação fica no ON (e não no WHERE): assim o analista sem chamados encerrados
--    continua na lista com 0. Se ela fosse para o WHERE, a linha com NULL seria descartada
--    e o LEFT JOIN viraria, na prática, um INNER JOIN (o Rodrigo Campos sumiria).
SELECT a.Nome, a.Equipe, COUNT(c.Id) AS Encerrados
FROM Analistas a
LEFT JOIN Chamados c ON c.AnalistaId = a.Id AND c.Situacao = 'Encerrado'
GROUP BY a.Id, a.Nome, a.Equipe
ORDER BY Encerrados DESC, a.Nome;

-- 9) INNER JOIN + GROUP BY + HAVING: projetos com chamados ainda não encerrados.
--    SUM(CASE ...) conta só as linhas que atendem à condição (um "COUNT com filtro").
--    HAVING filtra depois do agrupamento (WHERE filtra antes, linha a linha).
SELECT p.Nome,
       SUM(CASE WHEN c.Situacao <> 'Encerrado' THEN 1 ELSE 0 END) AS Abertos,
       SUM(CASE WHEN c.Situacao = 'Encerrado' THEN 1 ELSE 0 END) AS Encerrados,
       COUNT(*) AS Total
FROM Projetos p
INNER JOIN Chamados c ON c.ProjetoId = p.Id
GROUP BY p.Id, p.Nome
HAVING SUM(CASE WHEN c.Situacao <> 'Encerrado' THEN 1 ELSE 0 END) > 0
ORDER BY Abertos DESC;

-- 10) Chamados não encerrados por setor do solicitante (a seção de barras do painel).
SELECT s.Setor, COUNT(*) AS NaoEncerrados
FROM Chamados c
INNER JOIN Solicitantes s ON s.Id = c.SolicitanteId
WHERE c.Situacao <> 'Encerrado'
GROUP BY s.Setor
ORDER BY NaoEncerrados DESC;

-- 11) Encerrados nos últimos 7 dias e quanto tempo cada um levou (em dias, com 1 casa).
--    julianday() converte a data em número de dias; a diferença dá a duração.
--    O SLA (prazo por prioridade) é calculado no C# (Chamado.SituacaoSla), não aqui.
SELECT Id, Titulo, Prioridade,
       ROUND(julianday(DataEncerramento) - julianday(DataAbertura), 1) AS DiasParaResolver
FROM Chamados
WHERE Situacao = 'Encerrado'
  AND DataEncerramento >= datetime('now', 'localtime', '-7 days')
ORDER BY DiasParaResolver DESC;
