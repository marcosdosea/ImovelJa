using Core;
using Core.Service;
using ImovelJaWeb.Helpers;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace ImovelJaWeb.Controllers.Tests;

[TestClass]
public class PerfilControllerTests
{
    private Mock<IPessoaService> pessoaServiceMock = null!;
    private Mock<IAssinaturaService> assinaturaServiceMock = null!;
    private Mock<IPlanoService> planoServiceMock = null!;
    private Mock<IPessoaLogada> pessoaLogadaMock = null!;
    private PerfilController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        pessoaServiceMock = new Mock<IPessoaService>();
        assinaturaServiceMock = new Mock<IAssinaturaService>();
        planoServiceMock = new Mock<IPlanoService>();
        pessoaLogadaMock = new Mock<IPessoaLogada>();

        pessoaLogadaMock.Setup(pessoa => pessoa.GetIdPessoa()).Returns(1u);

        pessoaServiceMock
            .Setup(service => service.Get(1))
            .Returns(ObterPessoa());

        assinaturaServiceMock
            .Setup(service => service.GetByPessoa(1))
            .Returns(new Assinatura { Id = 3, IdPessoa = 1, IdPlano = 1, Status = "A", DataProximaCobranca = new DateTime(2027, 1, 10) });

        planoServiceMock
            .Setup(service => service.Get(1))
            .Returns(new Plano { Id = 1, Nome = "Básico", Valor = 0m, LimiteImoveisAnunciados = 1, Status = "A" });

        controller = new PerfilController(pessoaServiceMock.Object, assinaturaServiceMock.Object, planoServiceMock.Object, pessoaLogadaMock.Object)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };
    }

    [TestMethod]
    public void Index_QuandoHaPessoaLogada_DeveExibirOsDadosComDocumentoFormatadoEOPlano()
    {
        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var perfil = Assert.IsInstanceOfType<PerfilViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual("Maria José Santos", perfil.Nome);
        Assert.AreEqual("529.982.247-25", perfil.Documento);
        Assert.AreEqual("maria.santos@gmail.com", perfil.Email);

        var assinatura = Assert.IsInstanceOfType<AssinaturaViewModel>(viewResult.ViewData["Assinatura"]);
        Assert.AreEqual(3u, assinatura.Id);
        var plano = Assert.IsInstanceOfType<PlanoViewModel>(viewResult.ViewData["PlanoAtual"]);
        Assert.AreEqual("Básico", plano.Nome);
    }

    [TestMethod]
    public void Index_QuandoNaoHaPessoaLogada_DeveRetornarNotFound()
    {
        // Arrange
        pessoaLogadaMock.Setup(pessoa => pessoa.GetIdPessoa()).Returns((uint?)null);

        // Act
        var resultado = controller.Index();

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);
    }

    [TestMethod]
    public void IndexPost_QuandoDadosValidos_DeveAlterarSoNomeTelefoneEDataDeNascimento()
    {
        // Arrange: o formulário tenta trocar também o e-mail e o documento
        var perfil = new PerfilViewModel
        {
            Nome = "Maria José Santos Silva",
            Telefone = "(79) 99812-3456",
            DataNascimento = new DateTime(1985, 3, 15),
            Email = "outro@gmail.com",
            Documento = "111.444.777-35"
        };

        // Act
        var resultado = controller.Index(perfil);

        // Assert
        var redirectResult = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(PerfilController.Index), redirectResult.ActionName);

        pessoaServiceMock.Verify(
            service => service.Edit(It.Is<Pessoa>(pessoa =>
                pessoa.Nome == "Maria José Santos Silva"
                && pessoa.Telefone == "79998123456"
                && pessoa.DataNascimento == new DateTime(1985, 3, 15)
                && pessoa.Email == "maria.santos@gmail.com"
                && pessoa.Cpf == "52998224725")),
            Times.Once);
    }

    [TestMethod]
    public void IndexPost_QuandoPessoaFisicaSemDataDeNascimento_DeveRetornarViewSemAlterar()
    {
        // Arrange
        var perfil = new PerfilViewModel { Nome = "Maria José Santos" };

        // Act
        var resultado = controller.Index(perfil);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var modelo = Assert.IsInstanceOfType<PerfilViewModel>(viewResult.ViewData.Model);
        Assert.AreEqual("529.982.247-25", modelo.Documento);
        Assert.IsFalse(controller.ModelState.IsValid);

        pessoaServiceMock.Verify(service => service.Edit(It.IsAny<Pessoa>()), Times.Never);
    }

    [TestMethod]
    public void IndexPost_QuandoServicoRecusa_DeveRetornarViewComMensagemDeErro()
    {
        // Arrange
        pessoaServiceMock
            .Setup(service => service.Edit(It.IsAny<Pessoa>()))
            .Throws(new ServiceException("E-mail já cadastrado."));

        var perfil = new PerfilViewModel { Nome = "Maria", DataNascimento = new DateTime(1985, 3, 14) };

        // Act
        var resultado = controller.Index(perfil);

        // Assert
        Assert.IsInstanceOfType<ViewResult>(resultado);
        var erro = controller.ModelState[string.Empty]!.Errors.Single();
        Assert.AreEqual("E-mail já cadastrado.", erro.ErrorMessage);
    }

    private static Pessoa ObterPessoa()
    {
        return new Pessoa
        {
            Id = 1,
            Tipo = "F",
            Nome = "Maria José Santos",
            Email = "maria.santos@gmail.com",
            Telefone = "79998123456",
            Cpf = "52998224725",
            DataNascimento = new DateTime(1985, 3, 14),
            Status = "A"
        };
    }
}
