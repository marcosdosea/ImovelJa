using Core;
using Core.DTO;
using Core.Service;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ImovelJaWeb.Controllers.Tests;

[TestClass]
public class HomeControllerTests
{
    private Mock<IImovelService> imovelServiceMock = null!;
    private HomeController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        imovelServiceMock = new Mock<IImovelService>();

        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()))
            .Returns(new PaginaDTO<Imovel>
            {
                Itens = new List<Imovel> { ObterImovel(7, "Casa com quintal no Centro"), ObterImovel(5, "Kitnet perto da UFS") },
                Total = 2,
                Pagina = 1,
                TamanhoPagina = HomeController.QuantidadeRecentes
            });

        imovelServiceMock
            .Setup(service => service.GetImoveisComMiniatura(It.IsAny<IEnumerable<uint>>()))
            .Returns(new[] { 7u });

        controller = new HomeController(imovelServiceMock.Object);
    }

    [TestMethod]
    public void Index_QuandoHaAnunciosPublicos_DeveExibirOsMaisRecentesNaOrdemDoServico()
    {
        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var imoveis = Assert.IsInstanceOfType<IEnumerable<ImovelViewModel>>(viewResult.ViewData.Model).ToList();

        Assert.HasCount(2, imoveis);
        Assert.AreEqual(7u, imoveis[0].Id);
        Assert.AreEqual(5u, imoveis[1].Id);
    }

    [TestMethod]
    public void Index_QuandoBuscaOsRecentes_DevePedirAPrimeiraPaginaComQuatroAnuncios()
    {
        // Act
        controller.Index();

        // Assert
        imovelServiceMock.Verify(
            service => service.GetByFiltro(It.Is<ImovelFiltroDTO>(filtro =>
                filtro.Pagina == 1 && filtro.TamanhoPagina == HomeController.QuantidadeRecentes)),
            Times.Once);
    }

    [TestMethod]
    public void Index_QuandoAnuncioTemMiniatura_DeveInformarOCard()
    {
        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var comMiniatura = Assert.IsInstanceOfType<HashSet<uint>>(viewResult.ViewData["ImoveisComMiniatura"]);
        Assert.IsTrue(comMiniatura.Contains(7u));
        Assert.IsFalse(comMiniatura.Contains(5u));
    }

    [TestMethod]
    public void Index_QuandoNaoHaAnunciosPublicos_DeveRetornarListaVazia()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()))
            .Returns(new PaginaDTO<Imovel>());

        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var imoveis = Assert.IsInstanceOfType<IEnumerable<ImovelViewModel>>(viewResult.ViewData.Model);
        Assert.IsEmpty(imoveis);
    }

    private static Imovel ObterImovel(uint id, string nome)
    {
        return new Imovel
        {
            Id = id,
            Nome = nome,
            Tipo = "C",
            QuantidadeQuartos = 2,
            AreaTotal = 80m,
            Rua = "Rua Sete de Setembro, 245",
            Bairro = "Centro",
            Cep = "49500000",
            Cidade = "Itabaiana",
            Estado = "Sergipe",
            Valor = 1200m,
            Finalidade = "A",
            Status = "D",
            StatusValidacao = "A",
            IdPessoaProprietario = 1
        };
    }
}
