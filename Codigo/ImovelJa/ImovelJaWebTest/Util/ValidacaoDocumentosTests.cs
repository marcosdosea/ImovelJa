namespace Util.Tests;

[TestClass]
public class ValidacaoDocumentosTests
{
    [TestMethod]
    [DataRow("00000000000191")]
    [DataRow("00.000.000/0001-91")]
    [DataRow("00360305000104")]
    [DataRow("00.360.305/0001-04")]
    public void ValidarCnpj_QuandoCnpjValidoIniciadoEmZero_DeveRetornarVerdadeiro(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsTrue(valido);
    }

    [TestMethod]
    [DataRow("00000000000190")]
    [DataRow("00.000.000/0001-90")]
    public void ValidarCnpj_QuandoCnpjIniciadoEmZeroComDigitoVerificadorErrado_DeveRetornarFalso(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsFalse(valido);
    }

    [TestMethod]
    [DataRow("0000000000019A")]
    [DataRow("12ABC34501DEA5")]
    public void ValidarCnpj_QuandoDigitoVerificadorTemLetra_DeveRetornarFalsoSemLancarExcecao(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsFalse(valido);
    }

    [TestMethod]
    [DataRow("11222333000181")]
    [DataRow("11.222.333/0001-81")]
    public void ValidarCnpj_QuandoCnpjNumericoValido_DeveRetornarVerdadeiro(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsTrue(valido);
    }

    [TestMethod]
    [DataRow("12ABC34501DE35")]
    [DataRow("12.ABC.345/01DE-35")]
    [DataRow("A1B2C3D4E5F668")]
    [DataRow("00.ABC.DEF/0001-57")]
    [DataRow("12.abc.345/01de-35")]
    public void ValidarCnpj_QuandoCnpjAlfanumericoValido_DeveRetornarVerdadeiro(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsTrue(valido);
    }

    [TestMethod]
    [DataRow("12ABC34501DE36")]
    [DataRow("12.ABC.345/01DE-53")]
    [DataRow("00.000.00A/0001-91")]
    public void ValidarCnpj_QuandoCnpjAlfanumericoComDigitoVerificadorErrado_DeveRetornarFalso(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsFalse(valido);
    }

    [TestMethod]
    [DataRow("12ABC#4501DE35")]
    [DataRow("12ABC34501DE3")]
    [DataRow("12ÁBC34501DE35")]
    public void ValidarCnpj_QuandoCnpjComCaractereInvalidoOuTamanhoErrado_DeveRetornarFalso(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsFalse(valido);
    }

    [TestMethod]
    [DataRow("12.ABC.345/01DE-35", "12ABC34501DE35")]
    [DataRow("11.222.333/0001-81", "11222333000181")]
    [DataRow("12 ABC 345 01DE 35", "12ABC34501DE35")]
    [DataRow("12.abc.345/01de-35", "12ABC34501DE35")]
    public void NormalizarCnpj_QuandoCnpjComPontuacaoOuMinusculas_DeveRemoverAPontuacaoEDeixarMaiusculo(string cnpj, string esperado)
    {
        // Act
        var normalizado = Methods.NormalizarCnpj(cnpj);

        // Assert
        Assert.AreEqual(esperado, normalizado);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("00000000000000")]
    public void ValidarCnpj_QuandoCnpjVazioOuComDigitosIguais_DeveRetornarFalso(string cnpj)
    {
        // Act
        var valido = Methods.ValidarCnpj(cnpj);

        // Assert
        Assert.IsFalse(valido);
    }

    [TestMethod]
    [DataRow("00000000000191")]
    [DataRow("00.000.000/0001-91")]
    public void CnpjAttribute_QuandoCnpjValidoIniciadoEmZero_DeveSerValido(string cnpj)
    {
        // Arrange
        var atributo = new CnpjAttribute();

        // Act
        var valido = atributo.IsValid(cnpj);

        // Assert
        Assert.IsTrue(valido);
    }

    [TestMethod]
    [DataRow("12ABC34501DE35")]
    [DataRow("12.ABC.345/01DE-35")]
    public void CnpjAttribute_QuandoCnpjAlfanumericoValido_DeveSerValido(string cnpj)
    {
        // Arrange
        var atributo = new CnpjAttribute();

        // Act
        var valido = atributo.IsValid(cnpj);

        // Assert
        Assert.IsTrue(valido);
    }

    [TestMethod]
    [DataRow("0000000000019A")]
    [DataRow("00000000000190")]
    [DataRow("12.ABC.345/01DE-36")]
    public void CnpjAttribute_QuandoCnpjInvalido_DeveSerInvalidoSemLancarExcecao(string cnpj)
    {
        // Arrange
        var atributo = new CnpjAttribute();

        // Act
        var valido = atributo.IsValid(cnpj);

        // Assert
        Assert.IsFalse(valido);
    }

    [TestMethod]
    [DataRow("01310100")]
    [DataRow("01310-100")]
    [DataRow("49500000")]
    public void CepAttribute_QuandoCepValido_DeveSerValido(string cep)
    {
        // Arrange
        var atributo = new CepAttribute();

        // Act
        var valido = atributo.IsValid(cep);

        // Assert
        Assert.IsTrue(valido);
    }

    [TestMethod]
    [DataRow("0131010")]
    [DataRow("013101000")]
    [DataRow("0131A100")]
    public void CepAttribute_QuandoCepSemOitoDigitos_DeveSerInvalido(string cep)
    {
        // Arrange
        var atributo = new CepAttribute();

        // Act
        var valido = atributo.IsValid(cep);

        // Assert
        Assert.IsFalse(valido);
    }
}
