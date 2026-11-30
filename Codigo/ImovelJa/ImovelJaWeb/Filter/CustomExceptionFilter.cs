using Core.Service;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MySql.Data.MySqlClient;
using System.Diagnostics;

namespace ImovelJaWeb.Filter
{
    /// <summary>
    /// Trata as exceções que os controllers não tratam, exibindo a view de erro com uma mensagem para o usuário
    /// </summary>
    public class CustomExceptionFilter : IExceptionFilter
    {
        private const string MensagemInesperada = "Ocorreu um erro inesperado. Por favor, entre em contato com o administrador do sistema.";

        private readonly IModelMetadataProvider modelMetadataProvider;

        public CustomExceptionFilter(IModelMetadataProvider modelMetadataProvider)
        {
            this.modelMetadataProvider = modelMetadataProvider;
        }

        public void OnException(ExceptionContext context)
        {
            var exception = context.Exception;
            var result = new ViewResult
            {
                ViewName = "Error",
                ViewData = new ViewDataDictionary(modelMetadataProvider, context.ModelState)
                {
                    Model = new ErrorViewModel { RequestId = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier }
                }
            };

            result.ViewData["ErrorMessage"] = ObterMensagem(exception);
            result.ViewData["Exception"] = exception;

            context.ExceptionHandled = true;
            context.Result = result;
        }

        /// <summary>
        /// Define a mensagem exibida conforme o tipo da exceção
        /// </summary>
        /// <param name="exception">exceção lançada</param>
        /// <returns>mensagem para o usuário</returns>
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
        /// <returns>mensagem para o usuário</returns>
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
