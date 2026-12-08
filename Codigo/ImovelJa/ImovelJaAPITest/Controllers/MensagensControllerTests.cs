using Core;
using Core.Service;
using ImovelJaAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ImovelJaAPI.Tests;

namespace ImovelJaAPI.Controllers.Tests;

[TestClass]
public class MensagensControllerTests
{
    private Mock<IMensagemService> mensagemServiceMock = null!;
    private MensagensController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        mensagemServiceMock = new Mock<IMensagemService>();

        mensagemServiceMock
            .Setup(service => service.Create(It.IsAny<Mensagem>()))
            .Returns(10u);

        controller = new MensagensController(mensagemServiceMock.Object);
    }

    [TestMethod]
    public void Post_QuandoMensagemValida_DeveRetornarOkComOIdDaMensagem()
    {
        // Arrange
        var mensagem = ObterMensagemValida();

        // Act
        var resultado = controller.Post(mensagem);

        // Assert
        var okResult = Assert.IsInstanceOfType<OkObjectResult>(resultado.Result);
        Assert.AreEqual(10u, okResult.Value);

        mensagemServiceMock.Verify(service => service.Create(It.Is<Mensagem>(m =>
            m.Texto == "Olá, o imóvel ainda está disponível?" &&
            m.IdPessoaEnviou == 2 &&
            m.IdPessoaRecebeu == 1)), Times.Once);
    }

    [TestMethod]
    public void Post_QuandoDadosInvalidos_DeveRetornarBadRequestSemChamarOService()
    {
        // Arrange
        var mensagem = ObterMensagemValida();
        mensagem.Texto = string.Empty;
        controller.ModelState.AddModelError(nameof(MensagemViewModel.Texto), "A mensagem não pode estar em branco.");

        // Act
        var resultado = controller.Post(mensagem);

        // Assert
        Assert.IsInstanceOfType<BadRequestObjectResult>(resultado.Result);
        mensagemServiceMock.Verify(service => service.Create(It.IsAny<Mensagem>()), Times.Never);
    }

    [TestMethod]
    public void Post_QuandoMensagemEmBranco_DeveRetornarBadRequestComAMensagemDoService()
    {
        // Arrange
        var mensagem = ObterMensagemValida();
        mensagem.Texto = "   ";

        mensagemServiceMock
            .Setup(service => service.Create(It.IsAny<Mensagem>()))
            .Throws(new ServiceException("A mensagem não pode estar em branco."));

        // Act
        var resultado = controller.Post(mensagem);

        // Assert
        var badRequest = Assert.IsInstanceOfType<BadRequestObjectResult>(resultado.Result);
        Assert.AreEqual("A mensagem não pode estar em branco.", RespostaApi.MensagemDe(badRequest.Value));
    }

    [TestMethod]
    public void Post_QuandoDestinatarioIgualAoRemetente_DeveRetornarBadRequestComAMensagemDoService()
    {
        // Arrange
        var mensagem = ObterMensagemValida();
        mensagem.IdPessoaRecebeu = mensagem.IdPessoaEnviou;

        mensagemServiceMock
            .Setup(service => service.Create(It.IsAny<Mensagem>()))
            .Throws(new ServiceException("O destinatário deve ser diferente do remetente."));

        // Act
        var resultado = controller.Post(mensagem);

        // Assert
        var badRequest = Assert.IsInstanceOfType<BadRequestObjectResult>(resultado.Result);
        Assert.AreEqual("O destinatário deve ser diferente do remetente.", RespostaApi.MensagemDe(badRequest.Value));
    }

    [TestMethod]
    public void Post_QuandoConversaComecaNoAnuncio_DeveGravarOImovel()
    {
        // Arrange
        var mensagem = ObterMensagemValida();
        mensagem.IdImovel = 4;

        // Act
        controller.Post(mensagem);

        // Assert
        mensagemServiceMock.Verify(service => service.Create(It.Is<Mensagem>(item =>
            item.IdImovel == 4
            && item.IdPessoaEnviou == 2
            && item.IdPessoaRecebeu == 1)), Times.Once);
    }

    private static MensagemViewModel ObterMensagemValida()
    {
        return new MensagemViewModel
        {
            Texto = "Olá, o imóvel ainda está disponível?",
            IdPessoaEnviou = 2,
            IdPessoaRecebeu = 1
        };
    }
}
