using System.ComponentModel.DataAnnotations;
using Core;
using Core.Service;
using ImovelJaWeb.Areas.Identity.Data;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace ImovelJaWeb.Controllers.Tests;

[TestClass]
public class UsuarioControllerTests
{
    private Mock<IPessoaService> pessoaServiceMock = null!;
    private Mock<IImovelService> imovelServiceMock = null!;
    private Mock<UserManager<UsuarioIdentity>> userManagerMock = null!;
    private UsuarioController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        pessoaServiceMock = new Mock<IPessoaService>();
        imovelServiceMock = new Mock<IImovelService>();
        userManagerMock = new Mock<UserManager<UsuarioIdentity>>(
            Mock.Of<IUserStore<UsuarioIdentity>>(), null!, null!, null!, null!, null!, null!, null!, null!);

        userManagerMock
            .Setup(manager => manager.FindByEmailAsync("maria.santos@gmail.com"))
            .ReturnsAsync(new UsuarioIdentity { Email = "maria.santos@gmail.com" });

        pessoaServiceMock
            .Setup(service => service.GetUsuarios())
            .Returns(ObterPessoasDeTeste());

        pessoaServiceMock
            .Setup(service => service.Get(1))
            .Returns(ObterPessoaAlvo());

        pessoaServiceMock
            .Setup(service => service.Get(999))
            .Returns((Pessoa?)null);

        imovelServiceMock
            .Setup(service => service.GetByProprietario(1))
            .Returns(ObterImoveisDoProprietarioDeTeste());

        controller = new UsuarioController(
            pessoaServiceMock.Object,
            imovelServiceMock.Object,
            userManagerMock.Object)
        {
            TempData = new TempDataDictionary(
                new DefaultHttpContext(),
                Mock.Of<ITempDataProvider>())
        };
    }

    [TestMethod]
    public void Index_QuandoExistemPessoas_DeveRetornarViewComTodasAsPessoas()
    {
        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var pessoas = Assert.IsInstanceOfType<IEnumerable<PessoaViewModel>>(
            viewResult.ViewData.Model);

        Assert.HasCount(2, pessoas);

        var primeiraPessoa = pessoas.First();

        Assert.AreEqual(1u, primeiraPessoa.Id);
        Assert.AreEqual("Maria José Santos", primeiraPessoa.Nome);
        Assert.AreEqual("F", primeiraPessoa.Tipo);
        Assert.AreEqual("A", primeiraPessoa.Status);
        Assert.AreEqual(new DateTime(2026, 7, 21, 14, 30, 0), primeiraPessoa.DataCadastro);
        Assert.AreEqual("Profissional", primeiraPessoa.Plano);

        var segundaPessoa = pessoas.Last();
        Assert.IsNull(segundaPessoa.Plano);

        pessoaServiceMock.Verify(
            service => service.GetUsuarios(),
            Times.Once);
    }

    [TestMethod]
    public void Index_QuandoNaoExistemPessoas_DeveRetornarViewComColecaoVazia()
    {
        // Arrange
        pessoaServiceMock
            .Setup(service => service.GetUsuarios())
            .Returns(Array.Empty<Pessoa>());

        // Act
        var resultado = controller.Index();

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var pessoas = Assert.IsInstanceOfType<IEnumerable<PessoaViewModel>>(
            viewResult.ViewData.Model);

        Assert.IsEmpty(pessoas);

        pessoaServiceMock.Verify(
            service => service.GetUsuarios(),
            Times.Once);
    }

    [TestMethod]
    public void Details_QuandoPessoaExiste_DeveRetornarViewComPessoaEImoveis()
    {
        // Act
        var resultado = controller.Details(1);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var pessoa = Assert.IsInstanceOfType<PessoaViewModel>(
            viewResult.ViewData.Model);

        Assert.AreEqual(1u, pessoa.Id);
        Assert.AreEqual("Maria José Santos", pessoa.Nome);
        Assert.AreEqual("52998224725", pessoa.Cpf);
        Assert.AreEqual(new DateTime(2026, 7, 21, 14, 30, 0), pessoa.DataCadastro);
        Assert.AreEqual("Profissional", pessoa.Plano);

        var imoveis = Assert.IsInstanceOfType<IEnumerable<ImovelViewModel>>(
            viewResult.ViewData["imoveis"]);

        Assert.HasCount(2, imoveis);
        Assert.AreEqual("Casa com 3 quartos no Centro", imoveis.First().Nome);

        pessoaServiceMock.Verify(
            service => service.Get(1),
            Times.Once);
        imovelServiceMock.Verify(
            service => service.GetByProprietario(1),
            Times.Once);
    }

    [TestMethod]
    public void Details_QuandoAssinaturaCancelada_NaoDeveExibirPlanoComoAtivo()
    {
        // Arrange
        var pessoa = ObterPessoaAlvo();
        pessoa.Assinatura!.Status = "C";
        pessoaServiceMock.Setup(service => service.Get(1)).Returns(pessoa);

        // Act
        var resultado = controller.Details(1);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var modelo = Assert.IsInstanceOfType<PessoaViewModel>(viewResult.ViewData.Model);
        Assert.IsNull(modelo.Plano);
    }

    [TestMethod]
    public void Details_QuandoPessoaNaoPossuiImoveis_DeveRetornarViewComListaVazia()
    {
        // Arrange
        imovelServiceMock
            .Setup(service => service.GetByProprietario(1))
            .Returns(Array.Empty<Imovel>());

        // Act
        var resultado = controller.Details(1);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var imoveis = Assert.IsInstanceOfType<IEnumerable<ImovelViewModel>>(
            viewResult.ViewData["imoveis"]);

        Assert.IsEmpty(imoveis);
    }

    [TestMethod]
    public void Details_QuandoPessoaNaoExiste_DeveRetornarNotFound()
    {
        // Act
        var resultado = controller.Details(999);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);

        pessoaServiceMock.Verify(
            service => service.Get(999),
            Times.Once);
        imovelServiceMock.Verify(
            service => service.GetByProprietario(It.IsAny<uint>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Activate_QuandoPessoaExiste_DeveBloquearContaERedirecionarParaLista()
    {
        // Act
        var resultado = await controller.Activate(1, false);

        // Assert
        VerificarRedirecionamentoParaLista(resultado);

        pessoaServiceMock.Verify(
            service => service.Activate(1, false),
            Times.Once);

        Assert.AreEqual("Usuário bloqueado com sucesso.", controller.TempData["Mensagem"]);
        Assert.IsNull(controller.TempData["Erro"]);

        // O login de quem foi bloqueado deixa de valer
        userManagerMock.Verify(
            manager => manager.UpdateSecurityStampAsync(It.Is<UsuarioIdentity>(usuario => usuario.Email == "maria.santos@gmail.com")),
            Times.Once);
    }

    [TestMethod]
    public async Task Activate_QuandoPessoaNaoExiste_DeveRedirecionarComMensagemDeErro()
    {
        // Arrange
        const string mensagem = "Pessoa não encontrada.";

        pessoaServiceMock
            .Setup(service => service.Activate(999, false))
            .Throws(new ServiceException(mensagem));

        // Act
        var resultado = await controller.Activate(999, false);

        // Assert
        VerificarRedirecionamentoParaLista(resultado);

        Assert.AreEqual(mensagem, controller.TempData["Erro"]);
        Assert.IsNull(controller.TempData["Mensagem"]);
    }

    [TestMethod]
    public async Task Activate_QuandoPessoaExiste_DeveAtivarContaERedirecionarParaLista()
    {
        // Act
        var resultado = await controller.Activate(2, true);

        // Assert
        VerificarRedirecionamentoParaLista(resultado);

        pessoaServiceMock.Verify(
            service => service.Activate(2, true),
            Times.Once);

        Assert.AreEqual("Usuário ativado com sucesso.", controller.TempData["Mensagem"]);
        Assert.IsNull(controller.TempData["Erro"]);

        userManagerMock.Verify(
            manager => manager.UpdateSecurityStampAsync(It.IsAny<UsuarioIdentity>()),
            Times.Never);
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCpfValido_DeveSerValido()
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 1, Tipo = "F", Nome = "Maria José Santos", Cpf = "52998224725", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsFalse(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cpf))));
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCpfETelefoneTemMascara_DeveSerValido()
    {
        // Arrange: os campos chegam com a máscara do formulário
        var modelo = new PessoaViewModel { Id = 1, Tipo = "F", Nome = "Maria José Santos", Cpf = "529.982.247-25", Telefone = "(79) 99812-3456", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsFalse(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cpf))
            || resultado.MemberNames.Contains(nameof(PessoaViewModel.Telefone))));
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCpfComDigitoVerificadorErrado_DeveSerInvalido()
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 1, Tipo = "F", Nome = "Maria José Santos", Cpf = "52998224724", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsTrue(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cpf))
            && resultado.ErrorMessage == "CPF inválido"));
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCpfComDigitosRepetidos_DeveSerInvalido()
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 1, Tipo = "F", Nome = "Maria José Santos", Cpf = "11111111111", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsTrue(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cpf))
            && resultado.ErrorMessage == "CPF inválido"));
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCnpjValido_DeveSerValido()
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 2, Tipo = "J", Nome = "Imobiliária Central", Cnpj = "11222333000181", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsFalse(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cnpj))));
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCnpjValidoIniciadoEmZero_DeveSerValido()
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 2, Tipo = "J", Nome = "Banco do Brasil", Cnpj = "00000000000191", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsFalse(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cnpj))));
    }

    [TestMethod]
    public void PessoaViewModel_QuandoCnpjComDigitoVerificadorErrado_DeveSerInvalido()
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 2, Tipo = "J", Nome = "Imobiliária Central", Cnpj = "11222333000180", Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsTrue(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cnpj))
            && resultado.ErrorMessage == "CNPJ inválido"));
    }

    [TestMethod]
    [DataRow("12ABC34501DE35")]
    [DataRow("12.ABC.345/01DE-35")]
    [DataRow("12.abc.345/01de-35")]
    public void PessoaViewModel_QuandoCnpjAlfanumericoValido_DeveSerValido(string cnpj)
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 2, Tipo = "J", Nome = "Imobiliária Central", Cnpj = cnpj, Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsFalse(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cnpj))));
    }

    [TestMethod]
    [DataRow("12.ABC.345/01DE-36")] // dígito verificador errado
    [DataRow("12.ABC.345/01DE-AB")] // letras nos dígitos verificadores
    [DataRow("12ABC34501DE3")]      // faltando um caractere
    public void PessoaViewModel_QuandoCnpjAlfanumericoInvalido_DeveSerInvalido(string cnpj)
    {
        // Arrange
        var modelo = new PessoaViewModel { Id = 2, Tipo = "J", Nome = "Imobiliária Central", Cnpj = cnpj, Status = "A" };

        // Act
        var resultados = Validar(modelo);

        // Assert
        Assert.IsTrue(resultados.Any(resultado =>
            resultado.MemberNames.Contains(nameof(PessoaViewModel.Cnpj))
            && resultado.ErrorMessage == "CNPJ inválido"));
    }

    private static List<ValidationResult> Validar(PessoaViewModel modelo)
    {
        var contexto = new ValidationContext(modelo);
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, contexto, resultados, validateAllProperties: true);
        return resultados;
    }

    private static void VerificarRedirecionamentoParaLista(ActionResult resultado)
    {
        var redirectResult =
            Assert.IsInstanceOfType<RedirectToActionResult>(resultado);

        Assert.IsNull(redirectResult.ControllerName);
        Assert.AreEqual(
            nameof(UsuarioController.Index),
            redirectResult.ActionName);
    }

    private static Pessoa ObterPessoaAlvo()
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
            DataCadastro = new DateTime(2026, 7, 21, 14, 30, 0),
            Status = "A",
            Assinatura = new Assinatura
            {
                Id = 1,
                IdPessoa = 1,
                IdPlano = 2,
                Status = "A",
                IdPlanoNavigation = new Plano { Id = 2, Nome = "Profissional" }
            }
        };
    }

    private static IEnumerable<Pessoa> ObterPessoasDeTeste()
    {
        return
        [
            ObterPessoaAlvo(),
            new Pessoa
            {
                Id = 2,
                Tipo = "J",
                Nome = "Padaria Boa Massa Ltda",
                Email = "padaria@gmail.com",
                Telefone = "7932221111",
                Cnpj = "45723174000110",
                DataCadastro = new DateTime(2026, 8, 1, 10, 0, 0),
                Status = "B",
                Assinatura = new Assinatura
                {
                    Id = 2,
                    IdPessoa = 2,
                    IdPlano = 3,
                    Status = "C",
                    IdPlanoNavigation = new Plano { Id = 3, Nome = "Imobiliária" }
                }
            }
        ];
    }

    private static IEnumerable<Imovel> ObterImoveisDoProprietarioDeTeste()
    {
        return
        [
            new Imovel
            {
                Id = 1,
                Nome = "Casa com 3 quartos no Centro",
                Descricao = "Casa térrea com quintal amplo, próxima à Praça Fausto Cardoso.",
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
                StatusValidacao = "A",
                IdPessoaProprietario = 1
            },
            new Imovel
            {
                Id = 2,
                Nome = "Apartamento mobiliado perto da UFS",
                Descricao = "Apartamento de 2 quartos, a cinco minutos do campus.",
                Tipo = "A",
                AreaTotal = 65m,
                QuantidadeBanheiros = 1,
                QuantidadeQuartos = 2,
                QuantidadeVagasGaragem = 1,
                Rua = "Avenida Vereador Olímpio Grande, 1010",
                Bairro = "Porto",
                Cep = "49506036",
                Cidade = "Itabaiana",
                Estado = "Sergipe",
                Valor = 900m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                IdPessoaProprietario = 1
            }
        ];
    }
}