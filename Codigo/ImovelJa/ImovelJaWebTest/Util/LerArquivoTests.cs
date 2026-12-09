using System.Text;
using Microsoft.AspNetCore.Http;

namespace Util.Tests;

[TestClass]
public class LerArquivoTests
{
    [TestMethod]
    public void LerArquivo_QuandoArquivoTemConteudo_DeveRetornarOsMesmosBytes()
    {
        // Arrange
        var conteudo = Encoding.ASCII.GetBytes("contrato");
        var arquivo = new FormFile(new MemoryStream(conteudo), 0, conteudo.Length, "arquivo", "contrato.pdf");

        // Act
        var resultado = Methods.LerArquivo(arquivo);

        // Assert
        CollectionAssert.AreEqual(conteudo, resultado);
    }

    [TestMethod]
    public void LerArquivo_QuandoArquivoEstaVazio_DeveRetornarVetorVazio()
    {
        // Arrange
        var arquivo = new FormFile(new MemoryStream(), 0, 0, "arquivo", "vazio.pdf");

        // Act
        var resultado = Methods.LerArquivo(arquivo);

        // Assert
        Assert.IsEmpty(resultado);
    }
}
