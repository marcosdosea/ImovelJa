using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service.Tests;

[TestClass]
public class PessoaServiceTests
{
    private ImovelJaContext contexto = null!;
    private IPessoaService servicoPessoa = null!;

    [TestInitialize]
    public void Inicializar()
    {
        var nomeBanco = $"ImovelJa_{Guid.NewGuid()}";

        var opcoes = new DbContextOptionsBuilder<ImovelJaContext>()
            .UseInMemoryDatabase(nomeBanco)
            .Options;

        contexto = new ImovelJaContext(opcoes);

        contexto.Pessoas.AddRange(
            new Pessoa
            {
                Id = 1,
                Tipo = "F",
                Nome = "Maria José Santos",
                Email = "maria.santos@gmail.com",
                Telefone = "79998123456",
                Cpf = "52998224725",
                DataNascimento = new DateTime(1985, 3, 14),
                DataCadastro = new DateTime(2026, 7, 21, 14, 30, 0),
                Status = "A"
            },
            new Pessoa
            {
                Id = 2,
                Tipo = "F",
                Nome = "Bernardo Santos Silva",
                Email = "bernardo.sa@gmail.com",
                Telefone = "79996389554",
                Cpf = "12565478917",
                DataNascimento = new DateTime(2000, 5, 15),
                DataCadastro = new DateTime(2026, 8, 10, 9, 0, 0),
                Status = "A"
            },
            new Pessoa
            {
                Id = 3,
                Tipo = "J",
                Nome = "Posto Central de Lagarto",
                Email = "postoc@gmail.com",
                Telefone = "79998545126",
                Cnpj = "21326458000105",
                DataCadastro = new DateTime(2026, 8, 15, 11, 0, 0),
                Status = "A"
            },
            new Pessoa
            {
                Id = 4,
                Tipo = "J",
                Nome = "Universidade Federal de Sergipe",
                Email = "ufs@gmail.com",
                Telefone = "79998545145",
                Cnpj = "11258365000137",
                DataCadastro = new DateTime(2026, 9, 1, 10, 0, 0),
                Status = "A"
            },
            new Pessoa
            {
                // conta bloqueada
                Id = 5,
                Tipo = "F",
                Nome = "Eduarda Ávila Soltelo",
                Email = "eduarda@gmail.com",
                Telefone = "79998777145",
                Cpf = "12395874574",
                DataNascimento = new DateTime(1998, 8, 20),
                DataCadastro = new DateTime(2026, 9, 5, 16, 0, 0),
                Status = "B"
            },
            new Pessoa
            {
                // inquilino cadastrado por um proprietário, sem conta (sem e-mail)
                Id = 6,
                Tipo = "F",
                Nome = "Carlos Inquilino",
                Email = null,
                Cpf = "39053344705",
                DataNascimento = new DateTime(1992, 1, 25),
                Status = "A"
            });

        contexto.Planos.AddRange(
            new Plano
            {
                Id = 1,
                Nome = "Básico",
                Valor = 0m,
                LimiteImoveisAnunciados = 1,
                Status = "A"
            },
            new Plano
            {
                Id = 2,
                Nome = "Profissional",
                Valor = 49.90m,
                LimiteImoveisAnunciados = 5,
                Status = "A"
            },
            new Plano
            {
                Id = 3,
                Nome = "Imobiliária",
                Valor = 149.90m,
                LimiteImoveisAnunciados = 1000000,
                Status = "A"
            });

        contexto.Assinaturas.AddRange(
            new Assinatura
            {
                Id = 1,
                IdPessoa = 1,
                IdPlano = 2,
                DataContratacao = new DateTime(2026, 10, 10),
                DataProximaCobranca = new DateTime(2026, 11, 10),
                Status = "A"
            },
            new Assinatura
            {
                Id = 2,
                IdPessoa = 2,
                IdPlano = 3,
                DataContratacao = new DateTime(2026, 9, 10),
                DataProximaCobranca = new DateTime(2026, 10, 10),
                Status = "C"
            });

        contexto.SaveChanges();
        contexto.ChangeTracker.Clear();

        servicoPessoa = new PessoaService(contexto);
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void GetAll_QuandoExistemPessoas_DeveRetornarTodas()
    {
        // Act
        var pessoas = servicoPessoa.GetAll().ToList();

        // Assert
        Assert.HasCount(6, pessoas);

        CollectionAssert.AreEquivalent(
            new uint[] { 1, 2, 3, 4, 5, 6 },
            pessoas.Select(p => p.Id).ToList());
    }

    [TestMethod]
    public void GetAll_QuandoExistePessoaSemConta_DeveIncluirPessoaSemEmail()
    {
        // Act
        var pessoas = servicoPessoa.GetAll().ToList();

        // Assert
        var semConta = pessoas.Single(p => p.Email == null);

        Assert.AreEqual(6u, semConta.Id);
        Assert.AreEqual("Carlos Inquilino", semConta.Nome);
    }

    [TestMethod]
    public void Get_QuandoIdExiste_DeveRetornarPessoaCorrespondente()
    {
        // Act
        var pessoa = servicoPessoa.Get(1);

        // Assert
        Assert.IsNotNull(pessoa);
        Assert.AreEqual(1u, pessoa.Id);
        Assert.AreEqual("Maria José Santos", pessoa.Nome);
        Assert.AreEqual("F", pessoa.Tipo);
        Assert.AreEqual("maria.santos@gmail.com", pessoa.Email);
        Assert.AreEqual("52998224725", pessoa.Cpf);
    }

    [TestMethod]
    public void Get_QuandoIdNaoExiste_DeveRetornarNulo()
    {
        // Act
        var pessoa = servicoPessoa.Get(100);

        // Assert
        Assert.IsNull(pessoa);
    }

    [TestMethod]
    public void GetByEmail_QuandoEmailExiste_DeveRetornarPessoaCorrespondente()
    {
        // Act
        var pessoa = servicoPessoa.GetByEmail("bernardo.sa@gmail.com");

        // Assert
        Assert.IsNotNull(pessoa);
        Assert.AreEqual(2u, pessoa.Id);
        Assert.AreEqual("Bernardo Santos Silva", pessoa.Nome);
    }

    [TestMethod]
    public void GetByEmail_QuandoEmailNaoExiste_DeveRetornarNulo()
    {
        // Act
        var pessoa = servicoPessoa.GetByEmail("naocadastrado@gmail.com");

        // Assert
        Assert.IsNull(pessoa);
    }

    [TestMethod]
    public void Activate_QuandoAtivoFalso_DeveBloquearConta()
    {
        // Act
        servicoPessoa.Activate(1, false);

        // Assert
        var pessoa = servicoPessoa.Get(1);

        Assert.IsNotNull(pessoa);
        Assert.AreEqual("B", pessoa.Status);
    }

    [TestMethod]
    public void Activate_QuandoAtivoVerdadeiro_DeveAtivarConta()
    {
        // Act
        servicoPessoa.Activate(5, true);

        // Assert
        var pessoa = servicoPessoa.Get(5);

        Assert.IsNotNull(pessoa);
        Assert.AreEqual("A", pessoa.Status);
    }

    [TestMethod]
    public void Activate_QuandoPessoaNaoExiste_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoPessoa.Activate(100, true));

        // Assert
        Assert.AreEqual("Pessoa não encontrada.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoDadosValidos_DevePreencherDataCadastroEAtivarConta()
    {
        // Arrange
        var antes = DateTime.Now;
        var nova = new Pessoa
        {
            Tipo = "F",
            Nome = "Ana Souza",
            Email = "ana.souza@gmail.com",
            Telefone = "79991112222",
            Cpf = "11144477735",
            DataNascimento = new DateTime(1995, 6, 10)
        };

        // Act
        var id = servicoPessoa.Create(nova);

        // Assert
        var criada = servicoPessoa.Get(id);
        Assert.IsNotNull(criada);
        Assert.AreEqual("A", criada.Status);
        Assert.IsTrue(criada.DataCadastro >= antes);
        Assert.IsTrue(criada.DataCadastro <= DateTime.Now);
    }

    [TestMethod]
    public void Create_QuandoDadosValidos_DeveCriarAssinaturaAtivaNoPlanoBasico()
    {
        // Arrange
        var nova = new Pessoa
        {
            Tipo = "F",
            Nome = "Ana Souza",
            Email = "ana.souza@gmail.com",
            Cpf = "11144477735",
            DataNascimento = new DateTime(1995, 6, 10)
        };

        // Act
        var id = servicoPessoa.Create(nova);

        // Assert
        var assinatura = contexto.Assinaturas.AsNoTracking().Single(a => a.IdPessoa == id);
        Assert.AreEqual(1u, assinatura.IdPlano);
        Assert.AreEqual("A", assinatura.Status);
        Assert.AreEqual(DateTime.Today, assinatura.DataContratacao);
        Assert.AreEqual(DateTime.Today.AddMonths(1), assinatura.DataProximaCobranca);
    }

    [TestMethod]
    public void Create_QuandoCompletaPessoaSemConta_DeveCriarAssinaturaNoPlanoBasico()
    {
        // Arrange: o Carlos foi cadastrado como inquilino, sem conta e sem assinatura
        var cadastro = new Pessoa
        {
            Tipo = "F",
            Nome = "Carlos Inquilino",
            Email = "carlos.inquilino@gmail.com",
            Cpf = "39053344705",
            DataNascimento = new DateTime(1992, 1, 25)
        };

        // Act
        var id = servicoPessoa.Create(cadastro);

        // Assert
        var assinatura = contexto.Assinaturas.AsNoTracking().Single(a => a.IdPessoa == id);
        Assert.AreEqual(1u, assinatura.IdPlano);
        Assert.AreEqual("A", assinatura.Status);
    }

    [TestMethod]
    public void Create_QuandoPlanoBasicoNaoEstaCadastrado_DeveLancarServiceExceptionSemGravar()
    {
        // Arrange
        contexto.Planos.Remove(contexto.Planos.Single(p => p.Nome == "Básico"));
        contexto.SaveChanges();
        contexto.ChangeTracker.Clear();

        var nova = new Pessoa
        {
            Tipo = "F",
            Nome = "Ana Souza",
            Email = "ana.souza@gmail.com",
            Cpf = "11144477735",
            DataNascimento = new DateTime(1995, 6, 10)
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoPessoa.Create(nova));

        // Assert
        Assert.AreEqual("Plano Básico não cadastrado.", excecao.Message);
        Assert.HasCount(6, servicoPessoa.GetAll().ToList());
    }

    [TestMethod]
    public void VerificarCadastro_QuandoDadosValidos_NaoDeveGravarAPessoa()
    {
        // Arrange
        var nova = new Pessoa
        {
            Tipo = "F",
            Nome = "Ana Souza",
            Email = "ana.souza@gmail.com",
            Cpf = "11144477735",
            DataNascimento = new DateTime(1995, 6, 10)
        };

        // Act
        servicoPessoa.VerificarCadastro(nova);

        // Assert
        Assert.HasCount(6, servicoPessoa.GetAll().ToList());
    }

    [TestMethod]
    public void VerificarCadastro_QuandoCpfJaTemConta_DeveLancarServiceException()
    {
        // Arrange: o CPF é o da Maria, que já tem conta
        var nova = new Pessoa
        {
            Tipo = "F",
            Nome = "Outra Pessoa",
            Email = "outra.pessoa@gmail.com",
            Cpf = "52998224725",
            DataNascimento = new DateTime(1990, 1, 1)
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoPessoa.VerificarCadastro(nova));

        // Assert
        Assert.AreEqual("CPF já cadastrado.", excecao.Message);
    }

    [TestMethod]
    public void VerificarCadastro_QuandoEmailJaCadastrado_DeveLancarServiceException()
    {
        // Arrange
        var nova = new Pessoa
        {
            Tipo = "F",
            Nome = "Outra Maria",
            Email = "maria.santos@gmail.com",
            Cpf = "11144477735",
            DataNascimento = new DateTime(1990, 1, 1)
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoPessoa.VerificarCadastro(nova));

        // Assert
        Assert.AreEqual("E-mail já cadastrado.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoCompletaPessoaSemConta_DevePreencherDataCadastro()
    {
        // Arrange
        var antes = DateTime.Now;
        var cadastro = new Pessoa
        {
            Tipo = "F",
            Nome = "Carlos Inquilino",
            Email = "carlos.inquilino@gmail.com",
            Telefone = "79993334444",
            Cpf = "39053344705",
            DataNascimento = new DateTime(1992, 1, 25)
        };

        // Act
        var id = servicoPessoa.Create(cadastro);

        // Assert
        Assert.AreEqual(6u, id);
        var atualizada = servicoPessoa.Get(id);
        Assert.IsNotNull(atualizada);
        Assert.AreEqual("carlos.inquilino@gmail.com", atualizada.Email);
        Assert.IsTrue(atualizada.DataCadastro >= antes);
        Assert.IsTrue(atualizada.DataCadastro <= DateTime.Now);
    }

    [TestMethod]
    public void Edit_QuandoAlteraDados_DeveManterDataCadastroOriginal()
    {
        // Arrange
        var editada = new Pessoa
        {
            Id = 1,
            Tipo = "F",
            Nome = "Maria José Atualizada",
            Email = "maria.santos@gmail.com",
            Telefone = "79998123456",
            Cpf = "52998224725",
            DataNascimento = new DateTime(1985, 3, 14),
            DataCadastro = new DateTime(2030, 1, 1)
        };

        // Act
        servicoPessoa.Edit(editada);

        // Assert
        var salva = servicoPessoa.Get(1);
        Assert.IsNotNull(salva);
        Assert.AreEqual(new DateTime(2026, 7, 21, 14, 30, 0), salva.DataCadastro);
        Assert.AreEqual("Maria José Atualizada", salva.Nome);
    }

    [TestMethod]
    public void Get_QuandoPessoaPossuiAssinatura_DeveRetornarComAssinaturaEPlano()
    {
        // Act
        var pessoa = servicoPessoa.Get(1);

        // Assert
        Assert.IsNotNull(pessoa);
        Assert.AreEqual(new DateTime(2026, 7, 21, 14, 30, 0), pessoa.DataCadastro);
        Assert.IsNotNull(pessoa.Assinatura);
        Assert.AreEqual("A", pessoa.Assinatura.Status);
        Assert.AreEqual("Profissional", pessoa.Assinatura.IdPlanoNavigation.Nome);
    }

    [TestMethod]
    public void GetUsuarios_QuandoExistemUsuarios_DeveCarregarAssinaturaEPlanoSemIncluirPessoaSemEmail()
    {
        // Act
        var usuarios = servicoPessoa.GetUsuarios().ToList();

        // Assert
        Assert.HasCount(5, usuarios);
        Assert.IsFalse(usuarios.Any(u => u.Id == 6));

        var maria = usuarios.Single(u => u.Id == 1);
        Assert.IsNotNull(maria.Assinatura);
        Assert.AreEqual("Profissional", maria.Assinatura.IdPlanoNavigation.Nome);

        var bernardo = usuarios.Single(u => u.Id == 2);
        Assert.IsNotNull(bernardo.Assinatura);
        Assert.AreEqual("C", bernardo.Assinatura.Status);

        var posto = usuarios.Single(u => u.Id == 3);
        Assert.IsNull(posto.Assinatura);
    }
}