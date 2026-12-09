using Core;
using Core.Service;
using Microsoft.AspNetCore.Http;
using Moq;
using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

namespace ImovelJaWeb.Helpers.Tests;

[TestClass]
public class PessoaLogadaTests
{
    private Mock<IPessoaService> pessoaServiceMock = null!;
    private SessaoEmMemoria sessao = null!;
    private DefaultHttpContext httpContext = null!;
    private PessoaLogada pessoaLogada = null!;

    [TestInitialize]
    public void Inicializar()
    {
        pessoaServiceMock = new Mock<IPessoaService>();

        pessoaServiceMock
            .Setup(service => service.GetByEmail("maria.santos@gmail.com"))
            .Returns(new Pessoa { Id = 1, Email = "maria.santos@gmail.com", Status = "A" });

        pessoaServiceMock
            .Setup(service => service.GetByEmail("bernardo.sa@gmail.com"))
            .Returns(new Pessoa { Id = 2, Email = "bernardo.sa@gmail.com", Status = "B" });

        pessoaServiceMock
            .Setup(service => service.Get(1))
            .Returns(new Pessoa { Id = 1, Nome = "Maria José Santos", Email = "maria.santos@gmail.com", Status = "A" });

        sessao = new SessaoEmMemoria();
        httpContext = new DefaultHttpContext { Session = sessao };

        pessoaLogada = new PessoaLogada(
            new HttpContextAccessor { HttpContext = httpContext },
            pessoaServiceMock.Object);
    }

    [TestMethod]
    public void GetIdPessoa_QuandoNaoHaLogin_DeveRetornarNulo()
    {
        // Act
        var idPessoa = pessoaLogada.GetIdPessoa();

        // Assert
        Assert.IsNull(idPessoa);
        pessoaServiceMock.Verify(service => service.GetByEmail(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void GetIdPessoa_QuandoIdJaEstaNaSessao_DeveRetornarSemBuscarAPessoa()
    {
        // Arrange
        Entrar("maria.santos@gmail.com");
        sessao.SetInt32(PessoaLogada.SessionKeyIdPessoa, 7);

        // Act
        var idPessoa = pessoaLogada.GetIdPessoa();

        // Assert
        Assert.AreEqual(7u, idPessoa);
        pessoaServiceMock.Verify(service => service.GetByEmail(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void GetIdPessoa_QuandoIdNaoEstaNaSessao_DeveBuscarPeloEmailEGravarNaSessao()
    {
        // Arrange
        Entrar("maria.santos@gmail.com");

        // Act
        var idPessoa = pessoaLogada.GetIdPessoa();

        // Assert
        Assert.AreEqual(1u, idPessoa);
        Assert.AreEqual(1, sessao.GetInt32(PessoaLogada.SessionKeyIdPessoa));
        pessoaServiceMock.Verify(service => service.GetByEmail("maria.santos@gmail.com"), Times.Once);
    }

    [TestMethod]
    public void GetIdPessoa_QuandoPessoaEstaBloqueada_DeveRetornarNuloSemGravarNaSessao()
    {
        // Arrange
        Entrar("bernardo.sa@gmail.com");

        // Act
        var idPessoa = pessoaLogada.GetIdPessoa();

        // Assert
        Assert.IsNull(idPessoa);
        Assert.IsNull(sessao.GetInt32(PessoaLogada.SessionKeyIdPessoa));
    }

    [TestMethod]
    public void GetIdPessoa_QuandoNaoExistePessoaComOEmail_DeveRetornarNulo()
    {
        // Arrange
        Entrar("naocadastrado@gmail.com");

        // Act
        var idPessoa = pessoaLogada.GetIdPessoa();

        // Assert
        Assert.IsNull(idPessoa);
        Assert.IsNull(sessao.GetInt32(PessoaLogada.SessionKeyIdPessoa));
    }

    [TestMethod]
    public void GetPrimeiroNome_QuandoHaPessoaLogada_DeveRetornarSoOPrimeiroNome()
    {
        // Arrange
        Entrar("maria.santos@gmail.com");

        // Act
        var nome = pessoaLogada.GetPrimeiroNome();

        // Assert
        Assert.AreEqual("Maria", nome);
    }

    [TestMethod]
    public void GetPrimeiroNome_QuandoNaoHaLogin_DeveRetornarNulo()
    {
        // Act
        var nome = pessoaLogada.GetPrimeiroNome();

        // Assert
        Assert.IsNull(nome);
        pessoaServiceMock.Verify(service => service.Get(It.IsAny<uint>()), Times.Never);
    }

    private void Entrar(string email)
    {
        var identidade = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, email) }, "Teste");
        httpContext.User = new ClaimsPrincipal(identidade);
    }

    /// <summary>
    /// Sessão simples em memória, só para os testes
    /// </summary>
    private class SessaoEmMemoria : ISession
    {
        private readonly Dictionary<string, byte[]> dados = new();

        public bool IsAvailable => true;
        public string Id => "sessao-teste";
        public IEnumerable<string> Keys => dados.Keys;

        public void Clear() => dados.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => dados.Remove(key);
        public void Set(string key, byte[] value) => dados[key] = value;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => dados.TryGetValue(key, out value);
    }
}
