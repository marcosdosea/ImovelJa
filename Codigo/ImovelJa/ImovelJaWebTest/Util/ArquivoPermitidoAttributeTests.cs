using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Util.Tests;

[TestClass]
public class ArquivoPermitidoAttributeTests
{
    private const long CincoMegabytes = 5 * 1024 * 1024;

    private static readonly byte[] BytesPdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34];
    private static readonly byte[] BytesJpg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    private static readonly byte[] BytesPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [TestMethod]
    public void IsValid_QuandoValorNulo_DeveSerValido()
    {
        // Arrange
        var atributo = CriarAtributo();

        // Act
        var resultado = Validar(atributo, null);

        // Assert
        Assert.AreEqual(ValidationResult.Success, resultado);
    }

    [TestMethod]
    [DataRow("contrato.pdf", "application/pdf")]
    [DataRow("CONTRATO.PDF", "application/octet-stream")]
    public void IsValid_QuandoArquivoPdfValido_DeveSerValido(string nome, string contentType)
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo(BytesPdf, nome, contentType);

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.AreEqual(ValidationResult.Success, resultado);
    }

    [TestMethod]
    [DataRow("foto.jpg", "image/jpeg")]
    [DataRow("foto.jpeg", "application/octet-stream")]
    [DataRow("FOTO.JPEG", "image/jpeg")]
    public void IsValid_QuandoArquivoJpgValido_DeveSerValido(string nome, string contentType)
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo(BytesJpg, nome, contentType);

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.AreEqual(ValidationResult.Success, resultado);
    }

    [TestMethod]
    public void IsValid_QuandoArquivoPngValido_DeveSerValido()
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo(BytesPng, "comprovante.png", "image/png");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.AreEqual(ValidationResult.Success, resultado);
    }

    [TestMethod]
    public void IsValid_QuandoTamanhoExatamenteNoLimite_DeveSerValido()
    {
        // Arrange
        var atributo = new ArquivoPermitidoAttribute(TipoArquivo.Pdf, CincoMegabytes) { NomeArquivo = "contrato" };
        var arquivo = CriarArquivoMock(BytesPdf, "contrato.pdf", CincoMegabytes);

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.AreEqual(ValidationResult.Success, resultado);
    }

    [TestMethod]
    public void IsValid_QuandoExecutavelRenomeadoParaPdf_DeveSerInvalido()
    {
        // Arrange
        var atributo = CriarAtributo();
        var bytesExecutavel = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00 };
        var arquivo = CriarArquivo(bytesExecutavel, "programa.pdf", "application/pdf");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("O contrato deve ser um arquivo PDF, JPG ou PNG.", resultado.ErrorMessage);
    }

    [TestMethod]
    public void IsValid_QuandoTipoValidoMasNaoPermitidoParaOCampo_DeveSerInvalido()
    {
        // Arrange
        var atributo = new ArquivoPermitidoAttribute(TipoArquivo.Jpg | TipoArquivo.Png, CincoMegabytes)
        {
            NomeArquivo = "arquivo"
        };
        var arquivo = CriarArquivo(BytesPdf, "documento.pdf", "application/pdf");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("O arquivo deve ser um arquivo JPG ou PNG.", resultado.ErrorMessage);
    }

    [TestMethod]
    [DataRow("png_como_pdf.pdf")]
    [DataRow("png_como_jpg.jpg")]
    [DataRow("png_como_exe.exe")]
    public void IsValid_QuandoPngComExtensaoTrocada_DeveSerInvalido(string nome)
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo(BytesPng, nome, "image/png");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("A extensão do contrato não corresponde ao conteúdo do arquivo.", resultado.ErrorMessage);
    }

    [TestMethod]
    [DataRow("jpg_como_pdf.pdf")]
    [DataRow("jpg_como_png.png")]
    public void IsValid_QuandoJpgComExtensaoTrocada_DeveSerInvalido(string nome)
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo(BytesJpg, nome, "image/jpeg");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("A extensão do contrato não corresponde ao conteúdo do arquivo.", resultado.ErrorMessage);
    }

    [TestMethod]
    [DataRow("pdf_como_jpg.jpg")]
    [DataRow("pdf_como_png.png")]
    public void IsValid_QuandoPdfComExtensaoTrocada_DeveSerInvalido(string nome)
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo(BytesPdf, nome, "application/pdf");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("A extensão do contrato não corresponde ao conteúdo do arquivo.", resultado.ErrorMessage);
    }

    [TestMethod]
    public void IsValid_QuandoArquivoVazio_DeveSerInvalido()
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivo([], "vazio.pdf", "application/pdf");

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("O contrato não pode estar vazio.", resultado.ErrorMessage);
    }

    [TestMethod]
    public void IsValid_QuandoTamanhoAcimaDoLimite_DeveSerInvalido()
    {
        // Arrange
        var atributo = CriarAtributo();
        var arquivo = CriarArquivoMock(BytesPdf, "grande.pdf", CincoMegabytes + 1);

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("O contrato deve ter no máximo 5 MB.", resultado.ErrorMessage);
    }

    [TestMethod]
    public void IsValid_QuandoTamanhoAcimaDeLimiteMenor_DeveFormatarEmKilobytes()
    {
        // Arrange
        var atributo = new ArquivoPermitidoAttribute(TipoArquivo.Jpg, 512 * 1024) { NomeArquivo = "comprovante" };
        var arquivo = CriarArquivoMock(BytesJpg, "foto.jpg", 512 * 1024 + 1);

        // Act
        var resultado = Validar(atributo, arquivo);

        // Assert
        Assert.IsNotNull(resultado);
        Assert.AreEqual("O comprovante deve ter no máximo 512 KB.", resultado.ErrorMessage);
    }

    [TestMethod]
    public void TipoDoArquivo_QuandoBytesDeCadaFormato_DeveRetornarContentTypeCorreto()
    {
        Assert.AreEqual("application/pdf", Methods.TipoDoArquivo(BytesPdf));
        Assert.AreEqual("image/jpeg", Methods.TipoDoArquivo(BytesJpg));
        Assert.AreEqual("image/png", Methods.TipoDoArquivo(BytesPng));
        Assert.AreEqual("application/octet-stream", Methods.TipoDoArquivo(Encoding.ASCII.GetBytes("texto")));
        Assert.AreEqual("application/octet-stream", Methods.TipoDoArquivo([]));
        Assert.AreEqual("application/octet-stream", Methods.TipoDoArquivo(null));
    }

    [TestMethod]
    public void Construtor_QuandoParametrosInvalidos_DeveLancarExcecao()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new ArquivoPermitidoAttribute(0, CincoMegabytes));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ArquivoPermitidoAttribute(TipoArquivo.Pdf, 0));
    }

    private static ArquivoPermitidoAttribute CriarAtributo() =>
        new(TipoArquivo.Pdf | TipoArquivo.Jpg | TipoArquivo.Png, CincoMegabytes) { NomeArquivo = "contrato" };

    private static ValidationResult? Validar(ArquivoPermitidoAttribute atributo, IFormFile? arquivo)
    {
        var contexto = new ValidationContext(new object()) { MemberName = "Arquivo" };
        return atributo.GetValidationResult(arquivo, contexto);
    }

    private static IFormFile CriarArquivo(byte[] bytes, string nome, string contentType)
    {
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Arquivo", nome)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static IFormFile CriarArquivoMock(byte[] inicio, string nome, long tamanho)
    {
        var mock = new Mock<IFormFile>();
        mock.Setup(f => f.Length).Returns(tamanho);
        mock.Setup(f => f.FileName).Returns(nome);
        mock.Setup(f => f.OpenReadStream()).Returns(() => new MemoryStream(inicio));
        return mock.Object;
    }
}
