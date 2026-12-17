# Chamado #2026-0421: por que não consigo editar meu chamado?

> Chamado fictício (número, pessoa e setor inventados), para simular manutenção.

| Campo | Valor |
|---|---|
| Número | #2026-0421 (fictício) |
| Tipo | Requisição (dúvida) |
| Solicitante | Rafael Moreira (inventado) |
| Setor | Logística |
| Aberto em | 16/12/2026 14:20 |
| Prioridade | Baixa |
| Categoria | Sistemas internos > Sistema de Chamados |

## Descrição do usuário

> "Boa tarde. Pedi a instalação do leitor de PDF e o chamado já foi resolvido, mas eu queria
> acrescentar que preciso dele em mais um computador. Quando entro no chamado não tem botão de
> editar, e quando tento pelo endereço aparece 'Este chamado está encerrado e não pode ser editado'.
> Por que não consigo editar?"

## Investigação

1. **Reproduzir.** O chamado parecido no seed é o 3, "Instalar leitor de PDF", situação Encerrado.
   Com o app num banco temporário, saída real do curl:
   ```
   --- Detalhes 3:
       <dd class="tempo">Resolvido em 0 dias</dd>
   --- Editar 3:
   Este chamado está encerrado e não pode ser editado.
   ```
   Nos detalhes não há link de Editar nem de Encerrar, e a tela de edição só mostra o aviso.
2. **Onde a regra está** (de dentro para fora):
   - **Domínio** (a regra de verdade): `src/Chamados.Dominio/Chamado.cs`, linha 25 (`EstaEncerrado`)
     e linhas 62 a 66 (`Editar` lança `RegraDeNegocioException` se o chamado está encerrado).
     A mensagem fica em `src/Chamados.Dominio/Mensagens.cs`, linha 11.
   - **Controller MVC**: `src/Chamados.Web/Controllers/ChamadosController.cs`, linhas 152 a 155
     (o GET de Editar já avisa ao abrir a tela) e linha 188 (o POST chama `chamado.Editar(...)`;
     se alguém enviar o formulário mesmo assim, o domínio recusa e a mensagem volta para a tela).
   - **Views**: `Views/Chamados/Detalhes.cshtml`, linha 24 (só mostra Editar e Encerrar se
     `!Model.EstaEncerrado`) e `Views/Chamados/Editar.cshtml`, linha 13 (encerrado: mostra o aviso
     e não mostra o formulário).
   - **API**: `Controllers/Api/ChamadosApiController.cs`, linha 124: o PUT de um chamado encerrado
     devolve 409 Conflict.
3. **Conclusão:** não é erro. É a regra do sistema (regra do enunciado: "chamado encerrado não pode ser
   editado nem encerrado de novo"), e ela está protegida nas três camadas. O sistema também não tem
   a função "reabrir chamado".
4. **A tela está confusa?** Não achei nada confuso: a mensagem é clara e a tela de edição não deixa
   digitar à toa. Por isso **não houve mudança de código** neste chamado. (O chamado 01 é diferente:
   lá o botão sumia de um chamado que *podia* ser editado.)

## Causa

Comportamento esperado. Um chamado encerrado fica "congelado" para guardar o histórico do que foi
pedido e do que foi feito.

## Solução

Orientar o usuário a abrir um chamado novo, citando o número do anterior.

## Teste

Nenhum código mudou. A regra já é coberta por testes existentes, por exemplo
`ChamadoTestes.Editar_ChamadoEncerrado_LancaRegraDeNegocio`, `TelasChamadosTestes.EditarGet_ChamadoEncerrado_MostraAvisoSemFormulario`,
`TelasChamadosTestes.EditarPost_ChamadoEncerrado_MostraErroDaRegra` e, criado no chamado 01,
`TelasChamadosTestes.Detalhes_ChamadoEncerrado_NaoMostraBotoesEditarEEncerrar`.

## Resposta ao usuário

> Olá, Rafael, boa tarde!
>
> Quando um chamado é encerrado, ele fica guardado do jeito que estava, sem poder ser alterado.
> Fazemos assim para manter o registro certinho do que foi pedido e do que foi feito.
>
> Para o leitor de PDF no outro computador, por favor abra um chamado novo e, na descrição, diga
> qual é o computador e cite o chamado anterior ("igual ao chamado nº 3"). Assim a equipe já sabe
> o que fazer e o atendimento fica mais rápido.
>
> Obrigado pelo contato!
>
> Equipe de Suporte de TI

## Nota interna (equipe técnica)

- Regra em `Chamado.Editar` (domínio); o MVC só a reflete (botão oculto e aviso no GET), e o POST
  de edição ainda passa pelo domínio, então esconder o botão não é a única proteção.
- API: `PUT /api/chamados/{id}` em chamado encerrado → 409 Conflict com a mesma mensagem.
- Não existe "reabrir". Se aparecerem muitos pedidos assim, avaliar uma melhoria "Reabrir chamado"
  (nova transição Encerrado → Aberto, limpando `DataEncerramento`), o que muda a regra do enunciado
  e precisa de aprovação antes.
