using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service.Tests;

[TestClass]
public class MensagemServiceTests
{
    private ImovelJaContext contexto = null!;
    private IMensagemService servicoMensagem = null!;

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
                Status = "A"
            },
            new Pessoa
            {
                Id = 2,
                Tipo = "F",
                Nome = "João da Conceição",
                Email = "joao.conceicao@gmail.com",
                Telefone = "79998887766",
                Cpf = "39053344705",
                DataNascimento = new DateTime(1992, 8, 21),
                Status = "A"
            },
            new Pessoa
            {
                Id = 3,
                Tipo = "F",
                Nome = "Ana Souza",
                Email = "ana.souza@gmail.com",
                Telefone = "79997776655",
                Cpf = "15350946056",
                DataNascimento = new DateTime(1998, 1, 9),
                Status = "A"
            });

        contexto.Mensagems.AddRange(
            new Mensagem
            {
                Id = 3,
                Texto = "Perfeito, até mais!",
                DataEnvio = new DateTime(2026, 11, 9, 10, 10, 0),
                IdPessoaEnviou = 2,
                IdPessoaRecebeu = 1
            },
            new Mensagem
            {
                Id = 1,
                Texto = "Olá! O imóvel ainda está disponível?",
                DataEnvio = new DateTime(2026, 11, 9, 10, 0, 0),
                IdPessoaEnviou = 2,
                IdPessoaRecebeu = 1
            },
            new Mensagem
            {
                Id = 2,
                Texto = "Sim, João. Pode vir à tarde.",
                DataEnvio = new DateTime(2026, 11, 9, 10, 5, 0),
                IdPessoaEnviou = 1,
                IdPessoaRecebeu = 2
            },
            new Mensagem
            {
                Id = 4,
                Texto = "João, vi outro anúncio.",
                DataEnvio = new DateTime(2026, 11, 9, 11, 0, 0),
                IdPessoaEnviou = 3,
                IdPessoaRecebeu = 2
            });

        contexto.SaveChanges();

        servicoMensagem = new MensagemService(contexto);
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void Create_QuandoMensagemValida_DeveGravarComADataDeEnvio()
    {
        // Arrange
        var antes = DateTime.Now;
        var mensagem = new Mensagem
        {
            Texto = "Podemos visitar amanhã cedo?",
            IdPessoaEnviou = 2,
            IdPessoaRecebeu = 1
        };

        // Act
        var id = servicoMensagem.Create(mensagem);
        var gravada = servicoMensagem.Get(id);

        // Assert
        Assert.IsNotNull(gravada);
        Assert.AreEqual("Podemos visitar amanhã cedo?", gravada.Texto);
        Assert.AreEqual(2u, gravada.IdPessoaEnviou);
        Assert.AreEqual(1u, gravada.IdPessoaRecebeu);
        Assert.IsTrue(gravada.DataEnvio >= antes.AddSeconds(-1));
        Assert.IsTrue(gravada.DataEnvio <= DateTime.Now.AddSeconds(1));
    }

    [TestMethod]
    public void Create_QuandoTextoEmBranco_DeveLancarServiceException()
    {
        // Arrange
        var quantidade = contexto.Mensagems.Count();
        var mensagem = new Mensagem
        {
            Texto = "   ",
            IdPessoaEnviou = 2,
            IdPessoaRecebeu = 1
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoMensagem.Create(mensagem));

        // Assert
        Assert.AreEqual("A mensagem não pode estar em branco.", excecao.Message);
        Assert.AreEqual(quantidade, contexto.Mensagems.Count());
    }

    [TestMethod]
    public void Create_QuandoRemetenteIgualAoDestinatario_DeveLancarServiceException()
    {
        // Arrange
        var mensagem = new Mensagem
        {
            Texto = "Vou falar comigo mesmo.",
            IdPessoaEnviou = 1,
            IdPessoaRecebeu = 1
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoMensagem.Create(mensagem));

        // Assert
        Assert.AreEqual("O destinatário deve ser diferente do remetente.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoDestinatarioNaoExiste_DeveLancarServiceException()
    {
        // Arrange
        var mensagem = new Mensagem
        {
            Texto = "Olá, tem alguém aí?",
            IdPessoaEnviou = 1,
            IdPessoaRecebeu = 99
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoMensagem.Create(mensagem));

        // Assert
        Assert.AreEqual("Destinatário não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void Get_QuandoMensagemExiste_DeveRetornarAMensagem()
    {
        // Act
        var mensagem = servicoMensagem.Get(1);

        // Assert
        Assert.IsNotNull(mensagem);
        Assert.AreEqual("Olá! O imóvel ainda está disponível?", mensagem.Texto);
        Assert.AreEqual(2u, mensagem.IdPessoaEnviou);
        Assert.AreEqual(1u, mensagem.IdPessoaRecebeu);
    }

    [TestMethod]
    public void Get_QuandoMensagemNaoExiste_DeveRetornarNulo()
    {
        // Act
        var mensagem = servicoMensagem.Get(99);

        // Assert
        Assert.IsNull(mensagem);
    }

    [TestMethod]
    public void GetByPessoa_QuandoPessoaTemMensagens_DeveRetornarEnviadasERecebidasEmOrdem()
    {
        // Act
        var mensagens = servicoMensagem.GetByPessoa(1).ToList();

        // Assert
        Assert.HasCount(3, mensagens);
        Assert.IsTrue(mensagens.Any(mensagem => mensagem.IdPessoaEnviou == 1));
        Assert.IsTrue(mensagens.Any(mensagem => mensagem.IdPessoaRecebeu == 1));
        CollectionAssert.AreEqual(
            new[]
            {
                "Olá! O imóvel ainda está disponível?",
                "Sim, João. Pode vir à tarde.",
                "Perfeito, até mais!"
            },
            mensagens.Select(mensagem => mensagem.Texto).ToList());
    }

    [TestMethod]
    public void GetConversa_QuandoHaMensagensEntreAsDuas_DeveRetornarEnviadasERecebidasEmOrdem()
    {
        // Act
        var mensagens = servicoMensagem.GetConversa(1, 2, null).ToList();

        // Assert
        Assert.HasCount(3, mensagens);
        Assert.IsTrue(mensagens.Any(mensagem => mensagem.IdPessoaEnviou == 1 && mensagem.IdPessoaRecebeu == 2));
        Assert.IsTrue(mensagens.Any(mensagem => mensagem.IdPessoaEnviou == 2 && mensagem.IdPessoaRecebeu == 1));
        CollectionAssert.AreEqual(
            new[]
            {
                "Olá! O imóvel ainda está disponível?",
                "Sim, João. Pode vir à tarde.",
                "Perfeito, até mais!"
            },
            mensagens.Select(mensagem => mensagem.Texto).ToList());
    }

    [TestMethod]
    public void GetConversa_QuandoHaMensagemComOutraPessoa_DeveDeixarDeFora()
    {
        // Act
        var mensagens = servicoMensagem.GetConversa(1, 2, null).ToList();

        // Assert
        Assert.IsFalse(mensagens.Any(mensagem => mensagem.IdPessoaEnviou == 3 || mensagem.IdPessoaRecebeu == 3));
    }   

    [TestMethod]
    public void GetConversa_QuandoPessoaIgualOuAusente_DeveRetornarVazio()
    {
        // Act
        var mesmaPessoa = servicoMensagem.GetConversa(1, 1, null).ToList();
        var semDestinatario = servicoMensagem.GetConversa(1, 0, null).ToList();

        // Assert
        Assert.HasCount(0, mesmaPessoa);
        Assert.HasCount(0, semDestinatario);
    }

    [TestMethod]
    public void Create_QuandoConversaComecaNoAnuncio_DeveGravarOImovel()
    {
        // Arrange
        contexto.Imovels.Add(Imovel(7, "Casa no Centro"));
        contexto.SaveChanges();

        // Act
        var id = servicoMensagem.Create(new Mensagem
        {
            Texto = "A casa ainda está disponível?",
            IdPessoaEnviou = 2,
            IdPessoaRecebeu = 1,
            IdImovel = 7
        });
        var gravada = servicoMensagem.Get(id);

        // Assert
        Assert.IsNotNull(gravada);
        Assert.AreEqual(7u, gravada.IdImovel);
    }

    [TestMethod]
    public void Create_QuandoImovelNaoExiste_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoMensagem.Create(new Mensagem
        {
            Texto = "Olá, vi o anúncio.",
            IdPessoaEnviou = 2,
            IdPessoaRecebeu = 1,
            IdImovel = 99
        }));

        // Assert
        Assert.AreEqual("Imóvel não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void GetConversas_QuandoMesmasPessoasFalamDeDoisImoveis_DeveSepararAsConversas()
    {
        // Arrange
        contexto.Imovels.Add(Imovel(7, "Casa no Centro"));
        contexto.Imovels.Add(Imovel(8, "Apartamento no Porto"));
        contexto.Mensagems.AddRange(
            new Mensagem
            {
                Id = 10,
                Texto = "Sobre a casa.",
                DataEnvio = new DateTime(2026, 11, 10, 9, 0, 0),
                IdPessoaEnviou = 2,
                IdPessoaRecebeu = 1,
                IdImovel = 7
            },
            new Mensagem
            {
                Id = 11,
                Texto = "Sobre o apartamento.",
                DataEnvio = new DateTime(2026, 11, 10, 9, 5, 0),
                IdPessoaEnviou = 1,
                IdPessoaRecebeu = 2,
                IdImovel = 8
            });
        contexto.SaveChanges();

        // Act
        var conversas = servicoMensagem.GetConversas(2).ToList();
        var daCasa = servicoMensagem.GetConversa(2, 1, 7).ToList();
        var semImovel = servicoMensagem.GetConversa(2, 1, null).ToList();

        // Assert
        var casa = conversas.Single(conversa => conversa.IdImovel == 7);
        var apartamento = conversas.Single(conversa => conversa.IdImovel == 8);
        Assert.AreEqual(1u, casa.IdPessoa);
        Assert.AreEqual("Sobre a casa.", casa.Texto);
        Assert.AreEqual("Sobre o apartamento.", apartamento.Texto);
        Assert.HasCount(1, daCasa);
        Assert.AreEqual("Sobre a casa.", daCasa[0].Texto);
        Assert.HasCount(3, semImovel);
        Assert.IsTrue(semImovel.All(mensagem => mensagem.IdImovel == null));
        Assert.IsEmpty(servicoMensagem.GetConversas(0));
    }

    [TestMethod]
    public void GetConversas_QuandoChegaMensagemNova_DeveContarEZerarAoAbrirAConversa()
    {
        // Arrange
        contexto.Imovels.Add(Imovel(7, "Casa no Centro"));
        contexto.SaveChanges();
        var antes = DateTime.Now;

        servicoMensagem.Create(new Mensagem
        {
            Texto = "A casa ainda está disponível?",
            IdPessoaEnviou = 2,
            IdPessoaRecebeu = 1,
            IdImovel = 7
        });

        // Act
        var recebida = servicoMensagem.GetConversas(1).Single(conversa => conversa.IdImovel == 7);
        var enviada = servicoMensagem.GetConversas(2).Single(conversa => conversa.IdImovel == 7);
        var outra = servicoMensagem.GetConversas(1).Single(conversa => conversa.IdPessoa == 2 && conversa.IdImovel == null);

        servicoMensagem.MarcarComoLidas(1, 2, 7);

        var depois = servicoMensagem.GetConversas(1).Single(conversa => conversa.IdImovel == 7);
        var outraDepois = servicoMensagem.GetConversas(1).Single(conversa => conversa.IdPessoa == 2 && conversa.IdImovel == null);
        var lida = servicoMensagem.GetConversa(1, 2, 7).Single();
        var enviadaPorQuemLeu = servicoMensagem.GetConversa(1, 2, null)
            .Single(mensagem => mensagem.IdPessoaEnviou == 1);

        // Assert
        Assert.AreEqual(1, recebida.QuantidadeNaoLidas);
        Assert.AreEqual(0, enviada.QuantidadeNaoLidas);
        Assert.AreEqual(2, outra.QuantidadeNaoLidas);
        Assert.AreEqual(0, depois.QuantidadeNaoLidas);
        Assert.AreEqual(2, outraDepois.QuantidadeNaoLidas);
        Assert.IsNotNull(lida.DataLeitura);
        Assert.IsTrue(lida.DataLeitura >= antes.AddSeconds(-1));
        Assert.IsNull(enviadaPorQuemLeu.DataLeitura);
    }

    private static Imovel Imovel(uint id, string nome)
    {
        return new Imovel
        {
            Id = id,
            Nome = nome,
            Tipo = "C",
            Rua = "Rua da Aurora, 10",
            Bairro = "Centro",
            Cep = "49500000",
            Cidade = "Itabaiana",
            Estado = "Sergipe",
            Valor = 900m,
            Finalidade = "A",
            Status = "D",
            StatusValidacao = "A",
            IdPessoaProprietario = 1
        };
    }
}
