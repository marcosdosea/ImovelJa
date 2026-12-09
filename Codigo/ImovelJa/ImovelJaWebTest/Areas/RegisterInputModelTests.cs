using System.ComponentModel.DataAnnotations;
using ImovelJaWeb.Areas.Identity.Pages.Account;

namespace ImovelJaWeb.Areas.Identity.Pages.Account.Tests;

[TestClass]
public class RegisterInputModelTests
{
    private const string CpfValido = "529.982.247-25";
    private const string CnpjAlfanumericoValido = "12.ABC.345/01DE-35";

    [TestMethod]
    public void Validar_QuandoPessoaFisicaCompleta_NaoDeveTerErros()
    {
        // Act
        var erros = Validar(PessoaFisica());

        // Assert
        Assert.IsEmpty(erros);
    }

    [TestMethod]
    public void Validar_QuandoPessoaJuridicaComCnpjAlfanumerico_NaoDeveTerErros()
    {
        // Act
        var erros = Validar(PessoaJuridica());

        // Assert
        Assert.IsEmpty(erros);
    }

    [TestMethod]
    [DataRow(null, "O CPF é obrigatório.")]
    [DataRow("111.111.111-11", "CPF inválido.")]
    [DataRow("123.456.789-00", "CPF inválido.")]
    public void Validar_QuandoPessoaFisicaComCpfAusenteOuInvalido_DeveRecusarOCpf(string? cpf, string mensagem)
    {
        // Arrange
        var modelo = PessoaFisica();
        modelo.Cpf = cpf;

        // Act
        var erros = Validar(modelo);

        // Assert
        Assert.IsTrue(erros.Any(erro => erro.ErrorMessage == mensagem && erro.MemberNames.Contains(nameof(modelo.Cpf))));
    }

    [TestMethod]
    public void Validar_QuandoPessoaFisicaSemDataDeNascimento_DeveRecusarAData()
    {
        // Arrange
        var modelo = PessoaFisica();
        modelo.DataNascimento = null;

        // Act
        var erros = Validar(modelo);

        // Assert
        Assert.IsTrue(erros.Any(erro => erro.MemberNames.Contains(nameof(modelo.DataNascimento))));
    }

    [TestMethod]
    public void Validar_QuandoDataDeNascimentoFutura_DeveRecusarAData()
    {
        // Arrange
        var modelo = PessoaFisica();
        modelo.DataNascimento = DateTime.Today.AddDays(1);

        // Act
        var erros = Validar(modelo);

        // Assert
        Assert.IsTrue(erros.Any(erro => erro.ErrorMessage == "A data de nascimento não pode ser futura."));
    }

    [TestMethod]
    [DataRow(null, "O CNPJ é obrigatório.")]
    [DataRow("12.ABC.345/01DE-36", "CNPJ inválido.")]
    public void Validar_QuandoPessoaJuridicaComCnpjAusenteOuInvalido_DeveRecusarOCnpj(string? cnpj, string mensagem)
    {
        // Arrange
        var modelo = PessoaJuridica();
        modelo.Cnpj = cnpj;

        // Act
        var erros = Validar(modelo);

        // Assert
        Assert.IsTrue(erros.Any(erro => erro.ErrorMessage == mensagem && erro.MemberNames.Contains(nameof(modelo.Cnpj))));
    }

    [TestMethod]
    public void Validar_QuandoPessoaJuridica_NaoDeveExigirCpfNemDataDeNascimento()
    {
        // Arrange
        var modelo = PessoaJuridica();
        modelo.Cpf = "111.111.111-11";

        // Act
        var erros = Validar(modelo);

        // Assert
        Assert.IsEmpty(erros);
    }

    [TestMethod]
    public void Validar_QuandoTipoDePessoaInvalido_DeveRecusarOTipo()
    {
        // Arrange
        var modelo = PessoaFisica();
        modelo.Tipo = "X";

        // Act
        var erros = Validar(modelo);

        // Assert
        Assert.IsTrue(erros.Any(erro => erro.MemberNames.Contains(nameof(modelo.Tipo))));
    }

    [TestMethod]
    public void ParaPessoa_DeveGuardarDocumentoETelefoneSemPontuacao()
    {
        // Arrange
        var fisica = PessoaFisica();
        var juridica = PessoaJuridica();

        // Act
        var pessoaFisica = fisica.ParaPessoa();
        var pessoaJuridica = juridica.ParaPessoa();

        // Assert
        Assert.AreEqual("52998224725", pessoaFisica.Cpf);
        Assert.AreEqual("79999998888", pessoaFisica.Telefone);
        Assert.IsNull(pessoaFisica.Cnpj);
        Assert.AreEqual("12ABC34501DE35", pessoaJuridica.Cnpj);
        Assert.IsNull(pessoaJuridica.Cpf);
        Assert.IsNull(pessoaJuridica.DataNascimento);
    }

    private static RegisterModel.InputModel PessoaFisica()
    {
        return new RegisterModel.InputModel
        {
            Tipo = "F",
            Cpf = CpfValido,
            Nome = "Maria José Santos",
            DataNascimento = new DateTime(1990, 5, 10),
            Email = "maria@email.com",
            Telefone = "(79) 99999-8888",
            Password = "Senha@123",
            ConfirmPassword = "Senha@123"
        };
    }

    private static RegisterModel.InputModel PessoaJuridica()
    {
        return new RegisterModel.InputModel
        {
            Tipo = "J",
            Cnpj = CnpjAlfanumericoValido,
            Nome = "Imobiliária Centro",
            Email = "contato@imobiliaria.com",
            Password = "Senha@123",
            ConfirmPassword = "Senha@123"
        };
    }

    private static List<ValidationResult> Validar(RegisterModel.InputModel modelo)
    {
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), erros, validateAllProperties: true);
        return erros;
    }
}
