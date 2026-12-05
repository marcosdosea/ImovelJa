using Core.Service;
using ImovelJaAPI.Filter;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ImovelJaAPI.Filter.Tests;

[TestClass]
public class CustomExceptionFilterTests
{
    [TestMethod]
    public void OnException_QuandoServiceException_DeveRetornarBadRequestComAMensagemDoService()
    {
        // Arrange
        var contexto = CriarContexto(new ServiceException("Não é possível excluir um imóvel com histórico de aluguel."));

        // Act
        new CustomExceptionFilter().OnException(contexto);

        // Assert
        Assert.IsTrue(contexto.ExceptionHandled);
        var badRequest = Assert.IsInstanceOfType<BadRequestObjectResult>(contexto.Result);
        Assert.AreEqual(StatusCodes.Status400BadRequest, badRequest.StatusCode);
        Assert.AreEqual(
            "Não é possível excluir um imóvel com histórico de aluguel.",
            MensagemDe(badRequest.Value));
    }

    [TestMethod]
    public void OnException_QuandoErroInesperado_DeveRetornarErroInternoComAMensagemGenerica()
    {
        // Arrange
        var contexto = CriarContexto(new InvalidOperationException("detalhe interno"));

        // Act
        new CustomExceptionFilter().OnException(contexto);

        // Assert
        Assert.IsTrue(contexto.ExceptionHandled);
        var resultado = Assert.IsInstanceOfType<ObjectResult>(contexto.Result);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, resultado.StatusCode);
        var mensagem = MensagemDe(resultado.Value);
        Assert.DoesNotContain("detalhe interno", mensagem);
        Assert.Contains("administrador do sistema", mensagem);
    }

    [TestMethod]
    public void ObterMensagem_QuandoErroDoBancoSemMySqlException_DeveRetornarAMensagemGenerica()
    {
        // Arrange
        var excecao = new DbUpdateException("erro ao salvar", new InvalidOperationException("detalhe interno"));

        // Act
        var mensagem = CustomExceptionFilter.ObterMensagem(excecao);

        // Assert
        Assert.DoesNotContain("detalhe interno", mensagem);
        Assert.Contains("administrador do sistema", mensagem);
    }

    [TestMethod]
    [DataRow(1451, "em uso por outro cadastro")]
    [DataRow(1062, "Já existe um registro")]
    [DataRow(1406, "erro no banco de dados")]
    public void MensagemDoBanco_QuandoCodigoDoMySql_DeveRetornarAMensagemAmigavel(int numero, string trecho)
    {
        // Act
        var mensagem = CustomExceptionFilter.MensagemDoBanco(numero);

        // Assert
        Assert.Contains(trecho, mensagem);
    }

    private static string MensagemDe(object? valor)
    {
        Assert.IsNotNull(valor);
        var propriedade = valor.GetType().GetProperty("mensagem");
        Assert.IsNotNull(propriedade);
        return Assert.IsInstanceOfType<string>(propriedade.GetValue(valor));
    }

    private static ExceptionContext CriarContexto(Exception excecao)
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        return new ExceptionContext(actionContext, new List<IFilterMetadata>())
        {
            Exception = excecao
        };
    }
}
