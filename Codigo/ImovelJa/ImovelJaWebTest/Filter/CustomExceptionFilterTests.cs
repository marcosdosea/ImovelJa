using Core.Service;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ImovelJaWeb.Filter.Tests;

[TestClass]
public class CustomExceptionFilterTests
{
    [TestMethod]
    public void OnException_QuandoServiceException_DeveExibirAViewDeErroComAMensagemDoService()
    {
        // Arrange
        var contexto = CriarContexto(new ServiceException("Não é possível excluir um imóvel com histórico de aluguel."));

        // Act
        CriarFiltro().OnException(contexto);

        // Assert
        Assert.IsTrue(contexto.ExceptionHandled);
        var viewResult = Assert.IsInstanceOfType<ViewResult>(contexto.Result);
        Assert.AreEqual("Error", viewResult.ViewName);
        Assert.AreEqual("Não é possível excluir um imóvel com histórico de aluguel.", viewResult.ViewData["ErrorMessage"]);
        Assert.IsInstanceOfType<ServiceException>(viewResult.ViewData["Exception"]);
        Assert.IsInstanceOfType<ErrorViewModel>(viewResult.ViewData.Model);
    }

    [TestMethod]
    public void OnException_QuandoErroInesperado_DeveExibirAMensagemGenericaSemDetalhesDaExcecao()
    {
        // Arrange
        var contexto = CriarContexto(new InvalidOperationException("detalhe interno"));

        // Act
        CriarFiltro().OnException(contexto);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(contexto.Result);
        var mensagem = Assert.IsInstanceOfType<string>(viewResult.ViewData["ErrorMessage"]);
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

    private static CustomExceptionFilter CriarFiltro()
    {
        return new CustomExceptionFilter(new EmptyModelMetadataProvider());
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
