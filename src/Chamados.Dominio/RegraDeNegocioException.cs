namespace Chamados.Dominio;

// Exceção: um objeto que representa um erro e interrompe o fluxo normal
// do código até alguém tratá-lo com try/catch.
// Criamos uma exceção própria para separar "o usuário quebrou uma regra
// do sistema" (ex.: editar chamado encerrado) de erros inesperados.
// Mais tarde, a API vai transformar essa exceção em uma resposta 409 ou 400.
public class RegraDeNegocioException : Exception
{
    // ": base(mensagem)" repassa a mensagem para a classe Exception, que a guarda em Message.
    public RegraDeNegocioException(string mensagem) : base(mensagem)
    {
    }
}
