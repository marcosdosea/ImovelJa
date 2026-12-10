using Core;
using Core.Service;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ImovelJaWeb.Controllers.Tests;

[TestClass]
public class PainelControllerTests
{
    [TestMethod]
    public void Index_DeveExibirAsQuantidadesDeUsuariosAnunciosPendentesEPlanosAtivos()
    {
        // Arrange
        var pessoaServiceMock = new Mock<IPessoaService>();
        pessoaServiceMock
            .Setup(service => service.GetUsuarios())
            .Returns(new[] { new Pessoa { Id = 1 }, new Pessoa { Id = 2 }, new Pessoa { Id = 3 } });

        var imovelServiceMock = new Mock<IImovelService>();
        imovelServiceMock
            .Setup(service => service.GetByValidacao("P"))
            .Returns(new[] { new Imovel { Id = 4 }, new Imovel { Id = 5 } });

        var planoServiceMock = new Mock<IPlanoService>();
        planoServiceMock
            .Setup(service => service.GetAll())
            .Returns(new[]
            {
                new Plano { Id = 1, Nome = "Básico", Status = "A" },
                new Plano { Id = 2, Nome = "Profissional", Status = "A" },
                new Plano { Id = 3, Nome = "Premium", Status = "I" }
            });

        var controller = new PainelController(pessoaServiceMock.Object, imovelServiceMock.Object, planoServiceMock.Object);

        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var painel = Assert.IsInstanceOfType<PainelViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual(3, painel.Usuarios);
        Assert.AreEqual(2, painel.AnunciosPendentes);
        Assert.AreEqual(2, painel.PlanosAtivos);
    }
}
