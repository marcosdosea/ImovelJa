using Core;
using Core.DTO;
using Core.Service;
using ImovelJaWeb.Helpers;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace ImovelJaWeb.Controllers.Tests;

[TestClass]
public class ImovelFotoControllerTests
{
    private Mock<IImovelService> imovelServiceMock = null!;
    private Mock<IAluguelService> aluguelServiceMock = null!;
    private Mock<IPessoaLogada> pessoaLogadaMock = null!;
    private ImovelController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        imovelServiceMock = new Mock<IImovelService>();
        aluguelServiceMock = new Mock<IAluguelService>();
        pessoaLogadaMock = new Mock<IPessoaLogada>();

        aluguelServiceMock
            .Setup(service => service.GetByInquilino(It.IsAny<uint>()))
            .Returns(Array.Empty<Aluguel>());

        imovelServiceMock
            .Setup(service => service.GetDoProprietario(1, 1))
            .Returns(ObterImovel());

        imovelServiceMock
            .Setup(service => service.GetByProprietario(It.IsAny<uint>()))
            .Returns(Array.Empty<Imovel>());

        // Por padrão o anúncio está aprovado e disponível, então as fotos são públicas
        imovelServiceMock
            .Setup(service => service.Get(It.IsAny<uint>()))
            .Returns((uint id) => ObterImovel(id));

        controller = new ImovelController(imovelServiceMock.Object, aluguelServiceMock.Object, pessoaLogadaMock.Object);
    }

    [TestMethod]
    public void Create_QuandoFotosSaoEnviadas_DeveGravarArquivoEMiniaturaNaOrdem()
    {
        // Arrange
        Entrar(2);
        Imovel? gravado = null;
        var foto = Jpeg();
        var miniatura = Jpeg(12);
        var segunda = Png();

        imovelServiceMock
            .Setup(service => service.Create(It.IsAny<Imovel>()))
            .Callback<Imovel>(imovel => gravado = imovel)
            .Returns(10u);

        var modelo = ObterModelo(0, 2);

        // Act
        var resultado = controller.Create(
            modelo,
            new List<IFormFile> { Arquivo(foto, "sala.jpg"), Arquivo(segunda, "quarto.png") },
            new List<IFormFile> { Arquivo(miniatura, "sala-mini.jpg") });

        // Assert
        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual(nameof(ImovelController.Index), redirect.ActionName);
        Assert.IsNotNull(gravado);
        Assert.HasCount(2, gravado.FotoImovels);
        CollectionAssert.AreEqual(foto, gravado.FotoImovels.ElementAt(0).Arquivo);
        CollectionAssert.AreEqual(miniatura, gravado.FotoImovels.ElementAt(0).ArquivoMiniatura);
        CollectionAssert.AreEqual(segunda, gravado.FotoImovels.ElementAt(1).Arquivo);
        Assert.IsNull(gravado.FotoImovels.ElementAt(1).ArquivoMiniatura);
    }

    [TestMethod]
    public void Create_QuandoServicoRecusaAFoto_DeveVoltarComAMensagem()
    {
        // Arrange
        Entrar(2);
        const string mensagem = "A foto deve ser um arquivo JPEG ou PNG.";
        imovelServiceMock
            .Setup(service => service.Create(It.IsAny<Imovel>()))
            .Throws(new ServiceException(mensagem));

        // Act
        var resultado = controller.Create(
            ObterModelo(0, 2),
            new List<IFormFile> { Arquivo(new byte[] { 1, 2, 3, 4 }, "foto.gif") },
            null);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.AreEqual(mensagem, viewResult.ViewData.ModelState[string.Empty]!.Errors[0].ErrorMessage);
    }

    [TestMethod]
    public void Edit_QuandoFotosSaoAtualizadas_DeveManterAsInformadasEIncluirAsNovas()
    {
        // Arrange
        Entrar(1);
        List<FotoImovel>? recebidas = null;
        var nova = Jpeg();
        var miniatura = Jpeg(10);

        imovelServiceMock
            .Setup(service => service.Edit(It.IsAny<Imovel>(), It.IsAny<IEnumerable<FotoImovel>>()))
            .Callback<Imovel, IEnumerable<FotoImovel>>((_, fotos) => recebidas = fotos.ToList());

        // Act
        var resultado = controller.Edit(
            ObterModelo(),
            true,
            new uint[] { 8, 5 },
            new List<IFormFile> { Arquivo(nova, "nova.jpg") },
            new List<IFormFile> { Arquivo(miniatura, "nova-mini.jpg") });

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.IsNotNull(recebidas);
        Assert.HasCount(3, recebidas);
        Assert.AreEqual(8u, recebidas[0].Id);
        Assert.AreEqual(5u, recebidas[1].Id);
        Assert.AreEqual(0u, recebidas[2].Id);
        CollectionAssert.AreEqual(nova, recebidas[2].Arquivo);
        CollectionAssert.AreEqual(miniatura, recebidas[2].ArquivoMiniatura);

        imovelServiceMock.Verify(
            service => service.Edit(It.IsAny<Imovel>()),
            Times.Never);
    }

    [TestMethod]
    public void Edit_QuandoFormularioNaoTrataFotos_DeveEditarSemAlterarAsFotos()
    {
        // Arrange
        Entrar(1);

        // Act
        var resultado = controller.Edit(ObterModelo());

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        imovelServiceMock.Verify(service => service.Edit(It.Is<Imovel>(imovel => imovel.Id == 1)), Times.Once);
        imovelServiceMock.Verify(
            service => service.Edit(It.IsAny<Imovel>(), It.IsAny<IEnumerable<FotoImovel>>()),
            Times.Never);
    }

    [TestMethod]
    public void Edit_QuandoTodasAsFotosSaoRemovidas_DeveEnviarColecaoVazia()
    {
        // Arrange
        Entrar(1);
        List<FotoImovel>? recebidas = null;
        imovelServiceMock
            .Setup(service => service.Edit(It.IsAny<Imovel>(), It.IsAny<IEnumerable<FotoImovel>>()))
            .Callback<Imovel, IEnumerable<FotoImovel>>((_, fotos) => recebidas = fotos.ToList());

        // Act
        controller.Edit(ObterModelo(), true, Array.Empty<uint>(), null, null);

        // Assert
        Assert.IsNotNull(recebidas);
        Assert.IsEmpty(recebidas);
    }

    [TestMethod]
    public void Search_QuandoImovelTemMiniatura_DeveInformarOCard()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByFiltro(It.IsAny<ImovelFiltroDTO>()))
            .Returns(new PaginaDTO<Imovel>
            {
                Itens = [ObterImovel(3), ObterImovel(6)],
                Total = 2,
                Pagina = 1,
                TamanhoPagina = 10
            });

        imovelServiceMock
            .Setup(service => service.GetImoveisComMiniatura(It.IsAny<IEnumerable<uint>>()))
            .Returns(new[] { 3u });

        // Act
        var resultado = controller.Search(new ImovelFiltroViewModel { Termo = "casa" });

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var comMiniatura = Assert.IsInstanceOfType<HashSet<uint>>(viewResult.ViewData["ImoveisComMiniatura"]);
        Assert.IsTrue(comMiniatura.Contains(3u));
        Assert.IsFalse(comMiniatura.Contains(6u));
    }

    [TestMethod]
    public void Index_QuandoAnuncioTemMiniatura_DeveInformarOCard()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByProprietario(1))
            .Returns(new[] { ObterImovel() });

        imovelServiceMock
            .Setup(service => service.GetImoveisComMiniatura(It.IsAny<IEnumerable<uint>>()))
            .Returns(new[] { 1u });

        pessoaLogadaMock.Setup(pessoa => pessoa.GetIdPessoa()).Returns(1u);

        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var comMiniatura = Assert.IsInstanceOfType<HashSet<uint>>(viewResult.ViewData["ImoveisComMiniatura"]);
        Assert.IsTrue(comMiniatura.Contains(1u));
    }

    [TestMethod]
    public void Review_QuandoAnuncioTemMiniatura_DeveInformarOCard()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByValidacao("P"))
            .Returns(new[] { ObterImovel(), ObterImovel(2) });

        imovelServiceMock
            .Setup(service => service.GetImoveisComMiniatura(It.IsAny<IEnumerable<uint>>()))
            .Returns(new[] { 2u });

        // Act
        var resultado = controller.Review();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var comMiniatura = Assert.IsInstanceOfType<HashSet<uint>>(viewResult.ViewData["ImoveisComMiniatura"]);
        Assert.IsTrue(comMiniatura.Contains(2u));
        Assert.IsFalse(comMiniatura.Contains(1u));
    }

    [TestMethod]
    public void Details_QuandoImovelTemFotos_DeveInformarOsIdsNaOrdem()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetPublico(3))
            .Returns(ObterImovel(3));

        imovelServiceMock
            .Setup(service => service.GetIdsFotos(3))
            .Returns(new uint[] { 11, 12, 13 });

        imovelServiceMock
            .Setup(service => service.GetImoveisComMiniatura(It.IsAny<IEnumerable<uint>>()))
            .Returns(new[] { 3u });

        // Act
        var resultado = controller.Details(3);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var fotos = Assert.IsInstanceOfType<List<uint>>(viewResult.ViewData["Fotos"]);
        CollectionAssert.AreEqual(new uint[] { 11, 12, 13 }, fotos);
        Assert.AreEqual(true, viewResult.ViewData["TemMiniatura"]);
    }

    [TestMethod]
    public void Miniatura_QuandoExiste_DeveDevolverOArquivoReduzido()
    {
        // Arrange
        var reduzida = Jpeg(16);
        imovelServiceMock.Setup(service => service.GetMiniatura(4)).Returns(reduzida);

        // Act
        var resultado = controller.Miniatura(4);

        // Assert
        var arquivo = Assert.IsInstanceOfType<FileContentResult>(resultado);
        CollectionAssert.AreEqual(reduzida, arquivo.FileContents);
        Assert.AreEqual("image/jpeg", arquivo.ContentType);
    }

    [TestMethod]
    public void Miniatura_QuandoNaoExiste_DeveRetornarNotFound()
    {
        // Act
        var resultado = controller.Miniatura(4);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);
    }

    [TestMethod]
    public void Foto_QuandoExiste_DeveDevolverOArquivoInteiro()
    {
        // Arrange
        var inteira = Png();
        imovelServiceMock
            .Setup(service => service.GetFoto(9))
            .Returns(new FotoImovel { Id = 9, IdImovel = 1, Arquivo = inteira, ArquivoMiniatura = Jpeg(8) });

        // Act
        var resultado = controller.Foto(9);

        // Assert
        var arquivo = Assert.IsInstanceOfType<FileContentResult>(resultado);
        CollectionAssert.AreEqual(inteira, arquivo.FileContents);
        Assert.AreEqual("image/png", arquivo.ContentType);
    }

    [TestMethod]
    public void Foto_QuandoPedeMiniatura_DeveDevolverOArquivoReduzido()
    {
        // Arrange
        var reduzida = Jpeg(8);
        imovelServiceMock
            .Setup(service => service.GetFoto(9))
            .Returns(new FotoImovel { Id = 9, IdImovel = 1, Arquivo = Png(), ArquivoMiniatura = reduzida });

        // Act
        var resultado = controller.Foto(9, true);

        // Assert
        var arquivo = Assert.IsInstanceOfType<FileContentResult>(resultado);
        CollectionAssert.AreEqual(reduzida, arquivo.FileContents);
        Assert.AreEqual("image/jpeg", arquivo.ContentType);
    }

    [TestMethod]
    public void Foto_QuandoPedeMiniaturaQueNaoExiste_DeveDevolverOArquivoInteiro()
    {
        // Arrange
        var inteira = Png();
        imovelServiceMock
            .Setup(service => service.GetFoto(9))
            .Returns(new FotoImovel { Id = 9, IdImovel = 1, Arquivo = inteira, ArquivoMiniatura = null });

        // Act
        var resultado = controller.Foto(9, true);

        // Assert
        var arquivo = Assert.IsInstanceOfType<FileContentResult>(resultado);
        CollectionAssert.AreEqual(inteira, arquivo.FileContents);
        Assert.AreEqual("image/png", arquivo.ContentType);
    }

    [TestMethod]
    [DataRow("P", "D")] // pendente
    [DataRow("R", "D")] // reprovado
    [DataRow("A", "P")] // pausado
    public void Foto_QuandoAnuncioNaoEhPublicoESemLogin_DeveRetornarNotFound(string validacao, string status)
    {
        // Arrange
        AnuncioNaoPublico(4, validacao, status);
        imovelServiceMock
            .Setup(service => service.GetFoto(9))
            .Returns(new FotoImovel { Id = 9, IdImovel = 4, Arquivo = Png(), ArquivoMiniatura = Jpeg(8) });

        // Act
        var resultado = controller.Foto(9);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);
    }

    [TestMethod]
    public void Miniatura_QuandoAnuncioNaoEhPublicoEPessoaLogadaNaoEhODono_DeveRetornarNotFound()
    {
        // Arrange
        AnuncioNaoPublico(4, "P", "D");
        pessoaLogadaMock.Setup(pessoa => pessoa.GetIdPessoa()).Returns(2u);
        imovelServiceMock.Setup(service => service.GetMiniatura(4)).Returns(Jpeg(16));

        // Act
        var resultado = controller.Miniatura(4);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        imovelServiceMock.Verify(service => service.GetMiniatura(It.IsAny<uint>()), Times.Never);
    }

    [TestMethod]
    public void Miniatura_QuandoAnuncioNaoEhPublicoEPessoaLogadaEhODono_DeveDevolverOArquivo()
    {
        // Arrange
        AnuncioNaoPublico(4, "P", "D");
        pessoaLogadaMock.Setup(pessoa => pessoa.GetIdPessoa()).Returns(1u);
        var reduzida = Jpeg(16);
        imovelServiceMock.Setup(service => service.GetMiniatura(4)).Returns(reduzida);

        // Act
        var resultado = controller.Miniatura(4);

        // Assert
        var arquivo = Assert.IsInstanceOfType<FileContentResult>(resultado);
        CollectionAssert.AreEqual(reduzida, arquivo.FileContents);
    }

    [TestMethod]
    public void Miniatura_QuandoAnuncioNaoEhPublicoEUsuarioEhAdministrador_DeveDevolverOArquivo()
    {
        // Arrange
        AnuncioNaoPublico(4, "P", "D");
        var administrador = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "Administrador") }, "Teste");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(administrador) }
        };
        var reduzida = Jpeg(16);
        imovelServiceMock.Setup(service => service.GetMiniatura(4)).Returns(reduzida);

        // Act
        var resultado = controller.Miniatura(4);

        // Assert
        var arquivo = Assert.IsInstanceOfType<FileContentResult>(resultado);
        CollectionAssert.AreEqual(reduzida, arquivo.FileContents);
    }

    private void AnuncioNaoPublico(uint id, string validacao, string status)
    {
        var imovel = ObterImovel(id);
        imovel.StatusValidacao = validacao;
        imovel.Status = status;
        imovelServiceMock.Setup(service => service.Get(id)).Returns(imovel);
    }

    private void Entrar(uint idPessoa)
    {
        pessoaLogadaMock.Setup(pessoa => pessoa.GetIdPessoa()).Returns(idPessoa);
    }

    private static ImovelViewModel ObterModelo(uint id = 1, uint idPessoa = 1)
    {
        return new ImovelViewModel
        {
            Id = id,
            Nome = "Casa com 3 quartos no Centro",
            Descricao = "Casa térrea com quintal amplo.",
            Tipo = "C",
            AreaTotal = 180m,
            QuantidadeBanheiros = 2,
            QuantidadeQuartos = 3,
            QuantidadeVagasGaragem = 2,
            Rua = "Rua Sete de Setembro, 245",
            Bairro = "Centro",
            Cep = "49500000",
            Cidade = "Itabaiana",
            Estado = "Sergipe",
            Valor = 1200m,
            Finalidade = "A",
            Status = "D",
            StatusValidacao = "P",
            IdPessoaProprietario = idPessoa
        };
    }

    private static Imovel ObterImovel(uint id = 1)
    {
        return new Imovel
        {
            Id = id,
            Nome = "Casa com 3 quartos no Centro",
            Tipo = "C",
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

    private static IFormFile Arquivo(byte[] bytes, string nome)
    {
        var arquivo = new Mock<IFormFile>();
        arquivo.Setup(item => item.Length).Returns(bytes.Length);
        arquivo.Setup(item => item.FileName).Returns(nome);
        arquivo.Setup(item => item.CopyTo(It.IsAny<Stream>()))
            .Callback<Stream>(destino => destino.Write(bytes, 0, bytes.Length));
        return arquivo.Object;
    }

    private static byte[] Jpeg(int tamanho = 32)
    {
        var bytes = new byte[Math.Max(tamanho, 3)];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[2] = 0xFF;
        return bytes;
    }

    private static byte[] Png(int tamanho = 32)
    {
        var bytes = new byte[Math.Max(tamanho, 4)];
        bytes[0] = 0x89;
        bytes[1] = 0x50;
        bytes[2] = 0x4E;
        bytes[3] = 0x47;
        return bytes;
    }
}
