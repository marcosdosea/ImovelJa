using Core;
using Core.DTO;
using Core.Service;
using ImovelJaAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ImovelJaAPI.Controllers.Tests;

[TestClass]
public class ImoveisControllerTests
{
    private Mock<IImovelService> imovelServiceMock = null!;
    private ImoveisController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        imovelServiceMock = new Mock<IImovelService>();

        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()))
            .Returns(new PaginaDTO<Imovel>
            {
                Itens = new List<Imovel> { ObterImovelPublico(3), ObterImovelPublico(4) },
                Total = 2,
                Pagina = 1,
                TamanhoPagina = 10
            });

        imovelServiceMock
            .Setup(service => service.GetPublico(3))
            .Returns(ObterImovelPublico(3));

        imovelServiceMock
            .Setup(service => service.GetPublico(999))
            .Returns((Imovel?)null);

        controller = new ImoveisController(imovelServiceMock.Object);
    }

    [TestMethod]
    public void Get_QuandoFiltroInformado_DeveRetornarOkComOsImoveisEncontrados()
    {
        // Arrange
        var filtro = new ImovelFiltroViewModel
        {
            Termo = "Casa",
            Localizacao = "Itabaiana",
            Tipos = new List<string> { "C" },
            ValorMaximo = 2000m
        };

        // Act
        var resultado = controller.Get(filtro);

        // Assert
        var okResult = Assert.IsInstanceOfType<OkObjectResult>(resultado.Result);
        var pagina = Assert.IsInstanceOfType<PaginaDTO<ImovelViewModel>>(okResult.Value);
        var imoveis = pagina.Itens;

        Assert.HasCount(2, imoveis);
        Assert.AreEqual(2, pagina.Total);
        Assert.AreEqual(3u, imoveis.First().Id);
        Assert.AreEqual("Casa com quintal no Centro", imoveis.First().Nome);

        imovelServiceMock.Verify(service => service.GetByFiltro(It.Is<ImovelFiltroDTO>(dto =>
            dto.Termo == "Casa" &&
            dto.Localizacao == "Itabaiana" &&
            dto.Tipos!.Contains("C") &&
            dto.ValorMaximo == 2000m)), Times.Once);
    }

    [TestMethod]
    public void Get_QuandoPaginaInformada_DeveRepassarAPaginaEOTotal()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.Is<ImovelFiltroDTO>(dto =>
                dto.Termo == "Casa" &&
                dto.Pagina == 2 &&
                dto.TamanhoPagina == ImovelFiltroDTO.TamanhoPaginaPadrao)))
            .Returns(new PaginaDTO<Imovel>
            {
                Itens = new List<Imovel> { ObterImovelPublico(4) },
                Total = 12,
                Pagina = 2,
                TamanhoPagina = ImovelFiltroDTO.TamanhoPaginaPadrao
            });

        // Act
        var resultado = controller.Get(new ImovelFiltroViewModel
        {
            Termo = "Casa",
            Pagina = 2,
            TamanhoPagina = ImovelFiltroDTO.TamanhoPaginaPadrao
        });

        // Assert
        var okResult = Assert.IsInstanceOfType<OkObjectResult>(resultado.Result);
        var pagina = Assert.IsInstanceOfType<PaginaDTO<ImovelViewModel>>(okResult.Value);

        Assert.AreEqual(12, pagina.Total);
        Assert.AreEqual(2, pagina.Pagina);
        Assert.HasCount(1, pagina.Itens);
        Assert.AreEqual(4u, pagina.Itens.First().Id);
    }

    [TestMethod]
    public void Get_QuandoOServiceCorrigeAPagina_DeveDevolverOsValoresRetornados()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.Is<ImovelFiltroDTO>(dto =>
                dto.Pagina == 0 &&
                dto.TamanhoPagina == 80)))
            .Returns(new PaginaDTO<Imovel>
            {
                Itens = new List<Imovel>(),
                Total = 0,
                Pagina = ImovelFiltroDTO.PaginaPadrao,
                TamanhoPagina = ImovelFiltroDTO.TamanhoPaginaMaximo
            });

        // Act
        var resultado = controller.Get(new ImovelFiltroViewModel { Pagina = 0, TamanhoPagina = 80 });

        // Assert
        var okResult = Assert.IsInstanceOfType<OkObjectResult>(resultado.Result);
        var pagina = Assert.IsInstanceOfType<PaginaDTO<ImovelViewModel>>(okResult.Value);
        Assert.AreEqual(ImovelFiltroDTO.PaginaPadrao, pagina.Pagina);
        Assert.AreEqual(ImovelFiltroDTO.TamanhoPaginaMaximo, pagina.TamanhoPagina);
    }

    [TestMethod]
    public void Get_QuandoNenhumImovelAtendeAoFiltro_DeveRetornarOkComListaVazia()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()))
            .Returns(new PaginaDTO<Imovel> { Itens = new List<Imovel>(), Total = 0 });

        // Act
        var resultado = controller.Get(new ImovelFiltroViewModel { Termo = "Mansão" });

        // Assert
        var okResult = Assert.IsInstanceOfType<OkObjectResult>(resultado.Result);
        var pagina = Assert.IsInstanceOfType<PaginaDTO<ImovelViewModel>>(okResult.Value);

        Assert.IsEmpty(pagina.Itens);
        Assert.AreEqual(0, pagina.Total);
    }

    [TestMethod]
    public void Get_QuandoValorMinimoMaiorQueValorMaximo_DeveRetornarBadRequest()
    {
        // Arrange
        var filtro = new ImovelFiltroViewModel { ValorMinimo = 3000m, ValorMaximo = 1000m };

        // Act
        var resultado = controller.Get(filtro);

        // Assert
        Assert.IsInstanceOfType<BadRequestObjectResult>(resultado.Result);
        Assert.IsTrue(controller.ModelState.ContainsKey(nameof(ImovelFiltroViewModel.ValorMaximo)));
        imovelServiceMock.Verify(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()), Times.Never);
    }

    [TestMethod]
    public void Get_QuandoAreaMinimaMaiorQueAreaMaxima_DeveRetornarBadRequest()
    {
        // Arrange
        var filtro = new ImovelFiltroViewModel { AreaMinima = 200m, AreaMaxima = 80m };

        // Act
        var resultado = controller.Get(filtro);

        // Assert
        Assert.IsInstanceOfType<BadRequestObjectResult>(resultado.Result);
        Assert.IsTrue(controller.ModelState.ContainsKey(nameof(ImovelFiltroViewModel.AreaMaxima)));
        imovelServiceMock.Verify(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()), Times.Never);
    }

    [TestMethod]
    public void GetPorId_QuandoAnuncioEhPublico_DeveRetornarOkComOImovel()
    {
        // Act
        var resultado = controller.Get(3u);

        // Assert
        var okResult = Assert.IsInstanceOfType<OkObjectResult>(resultado.Result);
        var imovel = Assert.IsInstanceOfType<ImovelViewModel>(okResult.Value);

        Assert.AreEqual(3u, imovel.Id);
        Assert.AreEqual("Casa com quintal no Centro", imovel.Nome);
        Assert.AreEqual("Itabaiana", imovel.Cidade);
        Assert.AreEqual(1500m, imovel.Valor);
    }

    [TestMethod]
    public void GetPorId_QuandoAnuncioNaoExisteOuNaoEhPublico_DeveRetornarNotFound()
    {
        // Act
        var resultado = controller.Get(999u);

        // Assert
        var notFound = Assert.IsInstanceOfType<NotFoundObjectResult>(resultado.Result);
        Assert.AreEqual("Anúncio não encontrado.", MensagemDe(notFound.Value));
    }

    private static string MensagemDe(object? valor)
    {
        Assert.IsNotNull(valor);
        var propriedade = valor.GetType().GetProperty("mensagem");
        Assert.IsNotNull(propriedade);
        return Assert.IsInstanceOfType<string>(propriedade.GetValue(valor));
    }

    private static Imovel ObterImovelPublico(uint id)
    {
        return new Imovel
        {
            Id = id,
            Nome = "Casa com quintal no Centro",
            Descricao = "Casa térrea com quintal amplo.",
            Tipo = "C",
            AreaTotal = 150m,
            QuantidadeBanheiros = 2,
            QuantidadeQuartos = 3,
            QuantidadeVagasGaragem = 1,
            Rua = "Rua Sete de Setembro, 245",
            Bairro = "Centro",
            Cep = "49500000",
            Cidade = "Itabaiana",
            Estado = "Sergipe",
            Valor = 1500m,
            Finalidade = "A",
            Status = "D",
            StatusValidacao = "A",
            IdPessoaProprietario = 1
        };
    }
}
