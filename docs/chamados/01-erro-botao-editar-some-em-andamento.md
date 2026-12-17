# Chamado #2026-0412: botão "Editar" sumiu do meu chamado

> **Atenção:** este é um **erro plantado de propósito para simular manutenção**
> (como pedem as regras do projeto, etapa 5). O bug foi colocado no código, confirmado, coberto por um
> teste de regressão e corrigido. Tudo aqui é fictício: número, pessoa e setor.

| Campo | Valor |
|---|---|
| Número | #2026-0412 (fictício) |
| Tipo | Incidente (erro) |
| Solicitante | Bruno Tavares (inventado) |
| Setor | Contabilidade |
| Aberto em | 16/12/2026 09:40 |
| Prioridade | Média |
| Categoria | Sistemas internos > Sistema de Chamados |

## Descrição do usuário

> "Bom dia. Abri um chamado ontem e hoje ele está 'Em andamento'. Queria corrigir a descrição,
> porque esqueci de colocar o número da sala, mas o botão Editar sumiu. O botão Encerrar também
> não aparece. Em outro chamado meu, que ainda está 'Aberto', os botões aparecem normal. Isso
> é assim mesmo?"

## Investigação

1. **Reproduzir.** Subi o app num banco temporário (nunca no `chamados.db` do projeto):
   ```bash
   ConnectionStrings__Chamados="Data Source=/tmp/chamados-etapa5.db" \
     dotnet run --project src/Chamados.Web --no-launch-profile --urls http://127.0.0.1:5099
   ```
   No seed, o chamado 1 está Aberto e o chamado 2 está Em andamento. Procurei os links dos botões:
   ```bash
   curl -s http://127.0.0.1:5099/Chamados/Detalhes/1 | grep -o 'href="/Chamados/[A-Za-z]*/1"'
   curl -s http://127.0.0.1:5099/Chamados/Detalhes/2 | grep -o 'href="/Chamados/[A-Za-z]*/2"'
   curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5099/Chamados/Editar/2
   ```
   Saída real (com o bug):
   ```
   --- Chamado 1 (Aberto):
   href="/Chamados/Editar/1"
   href="/Chamados/Encerrar/1"
   --- Chamado 2 (Em andamento):
   --- GET /Chamados/Editar/2:
   200
   ```
   Ou seja: o chamado Em andamento não mostra nenhum botão, mas a página de edição dele abre
   normalmente (200) se a pessoa digitar o endereço. **A regra não proíbe editar; só a tela esconde.**

2. **Separar regra de tela.** A regra "encerrado não pode ser editado" fica no domínio
   (`src/Chamados.Dominio/Chamado.cs`, método `Editar`, que confere `EstaEncerrado`). Ela não fala
   nada de "Em andamento". Então o problema está na tela.

3. **Achar a tela.** Os botões ficam em `src/Chamados.Web/Views/Chamados/Detalhes.cshtml`.
   A condição que mostra os botões estava assim:
   ```cshtml
   @if (Model.Situacao == Situacao.Aberto)
   ```
   Isso só deixa passar chamados **Abertos**. O certo é "qualquer chamado que não esteja encerrado".

4. **Os testes pegaram?** Não. Rodei a suíte inteira com o bug no código:
   ```
   Aprovado!  – Com falha:     0, Aprovado:    85, Ignorado:     0, Total:    85
   ```
   Nenhum dos 85 testes olhava os botões da tela de Detalhes. **Lição:** testes verdes não provam
   que a tela está certa; eles só provam o que eles conferem.

## Causa

Uma comparação de situação trocada na view. Em vez de perguntar "o chamado **não** está encerrado?",
a tela perguntava "o chamado **está aberto**?". Com três situações (Aberto, EmAndamento, Encerrado),
essas duas perguntas não são a mesma coisa: EmAndamento fica de fora.

Diff do bug (como estava):
```diff
--- a/src/Chamados.Web/Views/Chamados/Detalhes.cshtml
+++ b/src/Chamados.Web/Views/Chamados/Detalhes.cshtml
@@ -19,7 +19,7 @@
 <div class="acoes">
     <a class="botao" asp-action="Index">Voltar para a lista</a>
-    @if (!Model.EstaEncerrado)
+    @if (Model.Situacao == Situacao.Aberto)
     {
         <a class="botao" asp-action="Editar" asp-route-id="@Model.Id">Editar</a>
         <a class="botao botao-perigo" asp-action="Encerrar" asp-route-id="@Model.Id">Encerrar</a>
```

## Teste de regressão (escrito antes da correção)

Em `tests/Chamados.Testes/TelasChamadosTestes.cs`:

- `Detalhes_ChamadoNaoEncerrado_MostraBotoesEditarEEncerrar` (Theory com o chamado 1 Aberto e o
  chamado 2 Em andamento): o HTML precisa ter os links `/Chamados/Editar/{id}` e `/Chamados/Encerrar/{id}`.
- `Detalhes_ChamadoEncerrado_NaoMostraBotoesEditarEEncerrar` (chamado 3): os links não podem aparecer,
  para a correção não "abrir demais".

Saída real **com o bug** (`dotnet test --filter "FullyQualifiedName~Detalhes_Chamado"`):
```
[xUnit.net 00:00:02.38]     Chamados.Testes.TelasChamadosTestes.Detalhes_ChamadoNaoEncerrado_MostraBotoesEditarEEncerrar(id: 2) [FAIL]
  Com falha Chamados.Testes.TelasChamadosTestes.Detalhes_ChamadoNaoEncerrado_MostraBotoesEditarEEncerrar(id: 2) [79 ms]
  Mensagem de erro:
   Assert.Contains() Failure: Sub-string not found
String:    "<!DOCTYPE html>\n<html lang="pt-BR">\n<head"···
Not found: "href="/Chamados/Editar/2""
Com falha! – Com falha:     1, Aprovado:     2, Ignorado:     0, Total:     3, Duração: 2 s - Chamados.Testes.dll (net10.0)
```
Falhou pelo motivo certo: só o caso Em andamento (id 2).

## Solução

Voltar a condição para a mesma propriedade que o domínio usa, `EstaEncerrado`:
```diff
-    @if (Model.Situacao == Situacao.Aberto)
+    @if (!Model.EstaEncerrado)
```
Usar `EstaEncerrado` (e não repetir a comparação na tela) deixa a regra num lugar só.

Saída real **depois da correção**:
```
Aprovado!  – Com falha:     0, Aprovado:     3, Ignorado:     0, Total:     3, Duração: 2 s - Chamados.Testes.dll (net10.0)
```
E com curl, o chamado 2 voltou a mostrar `href="/Chamados/Editar/2"` e `href="/Chamados/Encerrar/2"`
(saída na seção de verificação do chamado 02).

## Resposta ao usuário

> Olá, Bruno, bom dia!
>
> Obrigado por avisar, e desculpe o transtorno. Era um erro no sistema: quando o chamado passava
> para "Em andamento", os botões Editar e Encerrar deixavam de aparecer, mesmo sendo permitido usá-los.
>
> Já corrigimos. Pode abrir o seu chamado de novo e o botão Editar vai estar lá para você incluir
> o número da sala. Se a página ainda aparecer sem o botão, aperte F5 para recarregar.
>
> Qualquer coisa, é só responder este chamado.
>
> Equipe de Suporte de TI
