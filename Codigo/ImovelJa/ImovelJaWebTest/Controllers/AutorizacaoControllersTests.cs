using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaWeb.Controllers.Tests;

[TestClass]
public class AutorizacaoControllersTests
{
    private const string Administrador = "Administrador";

    [TestMethod]
    [DataRow(typeof(AluguelController))]
    [DataRow(typeof(AssinaturaController))]
    [DataRow(typeof(ImovelController))]
    [DataRow(typeof(MensagemController))]
    [DataRow(typeof(PagamentoController))]
    [DataRow(typeof(PerfilController))]
    public void Controller_DoUsuario_DeveExigirLoginSemPapel(Type controller)
    {
        // Act
        var autorizacao = controller.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        Assert.IsNotNull(autorizacao);
        Assert.IsNull(autorizacao.Roles);
        Assert.IsNull(controller.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [TestMethod]
    [DataRow(typeof(PainelController))]
    [DataRow(typeof(PlanoController))]
    [DataRow(typeof(UsuarioController))]
    public void Controller_DoAdministrador_DeveExigirOPapelDeAdministrador(Type controller)
    {
        // Act
        var autorizacao = controller.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        Assert.IsNotNull(autorizacao);
        Assert.AreEqual(Administrador, autorizacao.Roles);
        Assert.IsFalse(AcoesDe(controller).Any(acao => acao.GetCustomAttribute<AllowAnonymousAttribute>() != null));
    }

    [TestMethod]
    public void HomeController_DeveSerPublico()
    {
        // Assert
        Assert.IsNotNull(typeof(HomeController).GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [TestMethod]
    [DataRow(nameof(ImovelController.Search))]
    [DataRow(nameof(ImovelController.Details))]
    [DataRow(nameof(ImovelController.Miniatura))]
    [DataRow(nameof(ImovelController.Foto))]
    public void ImovelController_AcaoDaVitrine_DeveSerPublica(string nomeAcao)
    {
        // Act
        var acoes = AcoesDe(typeof(ImovelController)).Where(acao => acao.Name == nomeAcao).ToList();

        // Assert
        Assert.IsNotEmpty(acoes);
        Assert.IsTrue(acoes.All(acao => acao.GetCustomAttribute<AllowAnonymousAttribute>() != null));
    }

    [TestMethod]
    [DataRow(nameof(ImovelController.Review))]
    [DataRow(nameof(ImovelController.Validate))]
    public void ImovelController_AcaoDeAnalise_DeveExigirOPapelDeAdministrador(string nomeAcao)
    {
        // Act
        var acoes = AcoesDe(typeof(ImovelController)).Where(acao => acao.Name == nomeAcao).ToList();

        // Assert
        Assert.IsNotEmpty(acoes);
        Assert.IsTrue(acoes.All(acao => acao.GetCustomAttribute<AuthorizeAttribute>()?.Roles == Administrador));
    }

    [TestMethod]
    public void ImovelController_DemaisAcoes_NaoDevemSerPublicas()
    {
        // Arrange
        var publicas = new[]
        {
            nameof(ImovelController.Search),
            nameof(ImovelController.Details),
            nameof(ImovelController.Miniatura),
            nameof(ImovelController.Foto)
        };

        // Act
        var liberadas = AcoesDe(typeof(ImovelController))
            .Where(acao => !publicas.Contains(acao.Name)
                && acao.GetCustomAttribute<AllowAnonymousAttribute>() != null)
            .Select(acao => acao.Name)
            .ToList();

        // Assert
        Assert.IsEmpty(liberadas);
    }

    private static IEnumerable<MethodInfo> AcoesDe(Type controller)
    {
        return controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(metodo => !metodo.IsSpecialName && metodo.GetCustomAttribute<NonActionAttribute>() == null);
    }
}
