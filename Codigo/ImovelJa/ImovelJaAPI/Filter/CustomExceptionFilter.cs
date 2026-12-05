using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySql.Data.MySqlClient;

namespace ImovelJaAPI.Filter
{
    /// <summary>
    /// Trata as exceções que os controllers não tratam, devolvendo um código HTTP e uma mensagem em JSON
    /// </summary>
    public class CustomExceptionFilter : IExceptionFilter
    {
        private const string MensagemInesperada = "Ocorreu um erro inesperado. Por favor, entre em contato com o administrador do sistema.";

        public void OnException(ExceptionContext context)
        {
            var exception = context.Exception;
            var mensagem = ObterMensagem(exception);

            var resposta = new { mensagem };
            context.ExceptionHandled = true;
            context.Result = EhErroDeCliente(exception)
                ? new BadRequestObjectResult(resposta)
                : new ObjectResult(resposta) { StatusCode = StatusCodes.Status500InternalServerError };
        }

        /// <summary>
        /// Define a mensagem devolvida conforme o tipo da exceção
        /// </summary>
        /// <param name="exception">exceção lançada</param>
        /// <returns>mensagem para o cliente</returns>
        public static string ObterMensagem(Exception exception)
        {
            if (exception is ServiceException)
                return exception.Message;

            var mySqlException = ProcurarMySqlException(exception);
            if (mySqlException != null)
                return MensagemDoBanco(mySqlException.Number);

            return MensagemInesperada;
        }

        /// <summary>
        /// Traduz o código de erro do MySQL para uma mensagem amigável
        /// </summary>
        /// <param name="numero">código do erro do MySQL</param>
        /// <returns>mensagem para o cliente</returns>
        public static string MensagemDoBanco(int numero)
        {
            return numero switch
            {
                1451 => "Não é possível excluir este registro, pois ele está em uso por outro cadastro.",
                1062 => "Já existe um registro cadastrado com estes dados.",
                _ => "Ocorreu um erro no banco de dados. Por favor, entre em contato com o administrador do sistema."
            };
        }

        /// <summary>
        /// ServiceException e as restrições 1451 e 1062 do MySQL são erro do cliente: a resposta é 400.
        /// O Entity Framework lança o erro do MySQL dentro de uma DbUpdateException
        /// </summary>
        /// <param name="exception">exceção lançada</param>
        /// <returns>verdadeiro quando a resposta deve ser BadRequest</returns>
        private static bool EhErroDeCliente(Exception exception)
        {
            if (exception is ServiceException)
                return true;

            var mySqlException = ProcurarMySqlException(exception);
            return mySqlException != null && (mySqlException.Number == 1451 || mySqlException.Number == 1062);
        }

        /// <summary>
        /// O Entity Framework lança o erro do MySQL dentro de uma DbUpdateException,
        /// por isso a busca percorre as exceções internas
        /// </summary>
        /// <param name="exception">exceção lançada</param>
        /// <returns>a exceção do MySQL, ou nulo se não houver</returns>
        private static MySqlException? ProcurarMySqlException(Exception? exception)
        {
            while (exception != null)
            {
                if (exception is MySqlException mySqlException)
                    return mySqlException;
                exception = exception.InnerException;
            }
            return null;
        }
    }
}
