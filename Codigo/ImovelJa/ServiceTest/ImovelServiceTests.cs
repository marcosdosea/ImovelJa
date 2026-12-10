using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using Core.DTO;

namespace Service.Tests;

[TestClass]
public class ImovelServiceTests
{
    private ImovelJaContext contexto = null!;
    private IImovelService servicoImovel = null!;

    [TestInitialize]
    public void Inicializar()
    {
        var nomeBanco = $"ImovelJa_{Guid.NewGuid()}";

        var opcoes = new DbContextOptionsBuilder<ImovelJaContext>()
            .UseInMemoryDatabase(nomeBanco)
            .Options;

        contexto = new ImovelJaContext(opcoes);

        contexto.Pessoas.Add(new Pessoa
        {
            Id = 1,
            Tipo = "F",
            Nome = "Maria José Santos",
            Email = "maria.santos@gmail.com",
            Telefone = "79998123456",
            Cpf = "52998224725",
            DataNascimento = new DateTime(1985, 3, 14),
            Status = "A"
        });

        contexto.Pessoas.Add(new Pessoa
        {
            Id = 2,
            Tipo = "F",
            Nome = "João da Conceição",
            Email = "joao.conceicao@gmail.com",
            Telefone = "79998887766",
            Cpf = "39053344705",
            DataNascimento = new DateTime(1992, 8, 21),
            Status = "A"
        });

        contexto.Planos.Add(new Plano
        {
            Id = 1,
            Nome = "Básico",
            Valor = 0m,
            LimiteImoveisAnunciados = 1,
            Beneficios = "Anúncio de 1 imóvel",
            Status = "A"
        });

        contexto.Imovels.AddRange(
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
                StatusValidacao = "P",
                DataCadastro = new DateTime(2026, 7, 21, 14, 30, 0),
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
                StatusValidacao = "P",
                DataCadastro = new DateTime(2026, 7, 22, 9, 15, 0),
                IdPessoaProprietario = 1
            },
            new Imovel
            {
                Id = 3,
                Nome = "Studio no bairro São Cristóvão",
                Descricao = "Studio compacto com cozinha americana.",
                Tipo = "S",
                AreaTotal = 32m,
                QuantidadeBanheiros = 1,
                QuantidadeQuartos = 1,
                QuantidadeVagasGaragem = 0,
                Rua = "Rua Doutor Airton Teles, 88",
                Bairro = "São Cristóvão",
                Cep = "49504200",
                Cidade = "Itabaiana",
                Estado = "Sergipe",
                Valor = 650m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                IdPessoaProprietario = 1
            },
            new Imovel
            {
                Id = 4,
                Nome = "Terreno no Marianga",
                Descricao = "Terreno plano de esquina.",
                Tipo = "T",
                AreaTotal = 360m,
                Rua = "Rua Projetada B, s/n",
                Bairro = "Marianga",
                Cep = "49507000",
                Cidade = "Itabaiana",
                Estado = "Sergipe",
                Valor = 85000m,
                Finalidade = "V",
                Status = "D",
                StatusValidacao = "R",
                IdPessoaProprietario = 1
            },


            new Imovel
            {
                Id = 5,
                Nome = "Apartamento 2 quartos nos Jardins",
                Tipo = "A",
                AreaTotal = 62.5m,
                QuantidadeQuartos = 2,
                Rua = "Rua Itabaianinha, 410",
                Bairro = "Jardins",
                Cep = "49025000",
                Cidade = "Aracaju",
                Estado = "Sergipe",
                Valor = 1450.50m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                IdPessoaProprietario = 1
            },

            new Imovel
            {
                Id = 6,
                Nome = "Apartamento 3 quartos nos Jardins",
                Descricao = "Apartamento no ultimo andar.",
                Tipo = "A",
                AreaTotal = 82.5m,
                QuantidadeQuartos = 3,
                Rua = "Rua Itabaianinha, 430",
                Bairro = "Jardins",
                Cep = "49025000",
                Cidade = "Aracaju",
                Estado = "Sergipe",
                Valor = 1450.50m,
                Finalidade = "A",
                Status = "P",
                StatusValidacao = "A",
                IdPessoaProprietario = 1
            }

            );

        contexto.SaveChanges();

        servicoImovel = new ImovelService(contexto);
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void GetByValidacao_QuandoExistemAnunciosPendentes_DeveRetornarSomenteOsPendentes()
    {
        // Act
        var imoveis = servicoImovel.GetByValidacao("P").ToList();

        // Assert
        Assert.HasCount(2, imoveis);
        Assert.IsTrue(imoveis.All(imovel => imovel.StatusValidacao == "P"));

        CollectionAssert.AreEquivalent(
            new uint[] { 1, 2 },
            imoveis.Select(imovel => imovel.Id).ToList());
    }

    [TestMethod]
    public void GetByValidacao_QuandoNaoHaAnunciosPendentes_DeveRetornarColecaoVazia()
    {
        // Arrange
        contexto.Imovels.RemoveRange(
            contexto.Imovels.Where(imovel => imovel.StatusValidacao == "P"));
        contexto.SaveChanges();

        // Act
        var imoveis = servicoImovel.GetByValidacao("P").ToList();

        // Assert
        Assert.IsNotNull(imoveis);
        Assert.IsEmpty(imoveis);
    }

    [TestMethod]
    public void Get_QuandoIdExiste_DeveRetornarImovelCorrespondente()
    {
        // Act
        var imovel = servicoImovel.Get(1);

        // Assert
        Assert.IsNotNull(imovel);
        Assert.AreEqual(1u, imovel.Id);
        Assert.AreEqual("Casa com 3 quartos no Centro", imovel.Nome);
        Assert.AreEqual("C", imovel.Tipo);
        Assert.AreEqual("Rua Sete de Setembro, 245", imovel.Rua);
        Assert.AreEqual("Centro", imovel.Bairro);
        Assert.AreEqual("Itabaiana", imovel.Cidade);
        Assert.AreEqual(1200m, imovel.Valor);
        Assert.AreEqual("P", imovel.StatusValidacao);
        Assert.AreEqual(1u, imovel.IdPessoaProprietario);
    }

    [TestMethod]
    public void Get_QuandoIdNaoExiste_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.Get(999);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void Create_QuandoDadosSaoValidos_DeveGravarComoPendenteComADataDeEnvio()
    {
        // Arrange
        var antes = DateTime.Now;
        var imovel = new Imovel
        {
            Id = 7,
            Nome = "Kitnet mobiliada no Centro",
            Descricao = "Kitnet com cozinha planejada, a duas quadras do mercado municipal.",
            Tipo = "S",
            AreaTotal = 28m,
            QuantidadeBanheiros = 1,
            QuantidadeQuartos = 1,
            Rua = "Rua Capitão Mendes, 120",
            Bairro = "Centro",
            Cep = "49500003",
            Cidade = "Itabaiana",
            Estado = "Sergipe",
            Valor = 550m,
            Finalidade = "A",
            IdPessoaProprietario = 2
        };

        // Act
        var id = servicoImovel.Create(imovel);

        // Assert
        var criado = servicoImovel.Get(id);

        Assert.IsNotNull(criado);
        Assert.AreEqual("P", criado.StatusValidacao);
        Assert.AreEqual("D", criado.Status);
        Assert.IsTrue(criado.DataCadastro >= antes);
        Assert.IsTrue(criado.DataCadastro <= DateTime.Now);
    }

    [TestMethod]
    public void Edit_QuandoImovelExiste_DeveManterADataDeEnvioOriginal()
    {
        // Arrange
        var imovel = servicoImovel.Get(1);

        Assert.IsNotNull(imovel);

        imovel.Nome = "Casa com 3 quartos e quintal no Centro";
        imovel.DataCadastro = new DateTime(2026, 11, 10, 8, 0, 0);

        // Act
        servicoImovel.Edit(imovel);

        // Assert
        var editado = servicoImovel.Get(1);

        Assert.IsNotNull(editado);
        Assert.AreEqual("Casa com 3 quartos e quintal no Centro", editado.Nome);
        Assert.AreEqual(new DateTime(2026, 7, 21, 14, 30, 0), editado.DataCadastro);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioPendenteEAprovado_DeveAlterarStatusValidacaoParaAprovado()
    {
        // Act
        servicoImovel.Approve(1, true);

        // Assert
        var imovel = servicoImovel.Get(1);

        Assert.IsNotNull(imovel);
        Assert.AreEqual("A", imovel.StatusValidacao);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioPendenteEReprovado_DeveAlterarStatusValidacaoParaReprovado()
    {
        // Act
        servicoImovel.Approve(2, false);

        // Assert
        var imovel = servicoImovel.Get(2);

        Assert.IsNotNull(imovel);
        Assert.AreEqual("R", imovel.StatusValidacao);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioPendenteEValidado_DeveRemoverAnuncioDosPendentes()
    {
        // Act
        servicoImovel.Approve(1, true);

        // Assert
        var pendentes = servicoImovel.GetByValidacao("P").ToList();

        Assert.HasCount(1, pendentes);
        Assert.AreEqual(2u, pendentes[0].Id);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioPendenteEAprovado_DeveExibirAnuncioNaBusca()
    {
        // Act
        servicoImovel.Approve(1, true);

        // Assert
        var imoveis = servicoImovel.GetByFiltro(new ImovelFiltroDTO { Termo = "Casa com 3 quartos" }).Itens.ToList();

        Assert.HasCount(1, imoveis);
        Assert.AreEqual(1u, imoveis[0].Id);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioPendenteEReprovado_NaoDeveExibirAnuncioNaBusca()
    {
        // Act
        servicoImovel.Approve(2, false);

        // Assert
        var imoveis = servicoImovel.GetByFiltro(new ImovelFiltroDTO { Termo = "Apartamento mobiliado" }).Itens.ToList();

        Assert.IsNotNull(imoveis);
        Assert.IsEmpty(imoveis);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioJaFoiAprovado_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoImovel.Approve(3, false));

        // Assert
        Assert.AreEqual("Somente anúncios pendentes podem ser validados.", excecao.Message);

        var imovel = servicoImovel.Get(3);

        Assert.IsNotNull(imovel);
        Assert.AreEqual("A", imovel.StatusValidacao);
    }

    [TestMethod]
    public void Approve_QuandoAnuncioJaFoiReprovado_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoImovel.Approve(4, true));

        // Assert
        Assert.AreEqual("Somente anúncios pendentes podem ser validados.", excecao.Message);

        var imovel = servicoImovel.Get(4);

        Assert.IsNotNull(imovel);
        Assert.AreEqual("R", imovel.StatusValidacao);
    }

    [TestMethod]
    public void Approve_QuandoImovelNaoExiste_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoImovel.Approve(999, true));

        // Assert
        Assert.AreEqual("Imóvel não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void GetByFiltro_QuandoNaoExistemFiltros_DeveRetornarColecaoComTodosImoveis()
    {
        // Act
        var filtro = new ImovelFiltroDTO();
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;

        // Assert
        Assert.HasCount(2, imoveis);
    }

    [TestMethod]
    public void GetByFiltro_QuandoExistemImoveisQueAtendamOsCriterios_DeveRetornarSomenteImoveisQueAtendam()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            Termo = "Apartamento",
            Localizacao = "Jardins",
            Tipos = new List<string> { "A" },
            ValorMinimo = 1000m,
            ValorMaximo = 2000m,
            QuantidadeQuartos = 2
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.HasCount(1, imoveis);
        Assert.AreEqual(5u, imoveis.First().Id);
    }

    [TestMethod]
    public void GetByFiltro_QuandoNaoExistemImoveisQueAtendamOsCriterios_DeveRetornarColecaoVazia()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            Termo = "Casa",
            Localizacao = "Jardins",
            Tipos = new List<string> { "A" },
            ValorMinimo = 1000m,
            ValorMaximo = 2000m,
            QuantidadeQuartos = 2
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.IsNotNull(imoveis);
        Assert.IsEmpty(imoveis);
    }


    [TestMethod]
    public void GetByFiltro_QuandoExistemImoveisQueAtendamOsCriteriosPorArea_DeveRetornarSomenteImoveisQueAtendam()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            AreaMinima = 60m,
            AreaMaxima = 90m
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.HasCount(1, imoveis);
        CollectionAssert.AreEquivalent(
            new uint[] { 5 },
            imoveis.Select(imovel => imovel.Id).ToList());
    }

    [TestMethod]
    public void GetByFiltro_QuandoExistemImoveisQueAtendamOsCriteriosPorQuantidadeQuartos_DeveRetornarSomenteImoveisQueAtendam()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            QuantidadeQuartos = 1
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.HasCount(1, imoveis);
        Assert.AreEqual(3u, imoveis.First().Id);
    }

    [TestMethod]
    public void GetByFiltro_QuandoExistemImoveisQueAtendamOsCriteriosPorValor_DeveRetornarSomenteImoveisQueAtendam()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            ValorMinimo = 600m,
            ValorMaximo = 1000m
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.HasCount(1, imoveis);
        Assert.AreEqual(3u, imoveis.First().Id);
    }

    [TestMethod]
    public void GetByFiltro_QuandoExistemImoveisQueAtendamOsCriteriosPorTipo_DeveRetornarSomenteImoveisQueAtendam()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            Tipos = new List<string> { "A" }
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.HasCount(1, imoveis);
        CollectionAssert.AreEquivalent(
            new uint[] { 5 },
            imoveis.Select(imovel => imovel.Id).ToList());
    }

    [TestMethod]
    public void GetByFiltro_QuandoExistemImoveisQueAtendamOsCriteriosPorTermo_DeveRetornarSomenteImoveisQueAtendam()
    {
        // Act
        var filtro = new ImovelFiltroDTO
        {
            Termo = "Studio"
        };
        var imoveis = servicoImovel.GetByFiltro(filtro).Itens;
        // Assert
        Assert.HasCount(1, imoveis);
        Assert.AreEqual(3u, imoveis.First().Id);
    }

    [TestMethod]
    public void GetPublico_QuandoImovelAprovadoEDisponivel_DeveRetornarImovel()
    {
        // Act
        var imovel = servicoImovel.GetPublico(3);

        // Assert
        Assert.IsNotNull(imovel);
        Assert.AreEqual(3u, imovel.Id);
        Assert.AreEqual("A", imovel.StatusValidacao);
        Assert.AreEqual("D", imovel.Status);
    }

    [TestMethod]
    public void GetPublico_QuandoAnuncioPendente_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.GetPublico(1);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void GetPublico_QuandoAnuncioReprovado_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.GetPublico(4);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void GetPublico_QuandoImovelAprovadoMasAlugado_DeveRetornarNulo()
    {
        // Arrange
        var alugado = contexto.Imovels.Find(5u)!;
        alugado.Status = "A";
        contexto.SaveChanges();

        // Act
        var imovel = servicoImovel.GetPublico(5);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void GetPublico_QuandoImovelAprovadoMasPausado_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.GetPublico(6);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void GetPublico_QuandoImovelNaoExiste_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.GetPublico(999);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void GetDoProprietario_QuandoImovelPertenceAPessoa_DeveRetornarImovel()
    {
        // Act
        var imovel = servicoImovel.GetDoProprietario(6, 1);

        // Assert
        Assert.IsNotNull(imovel);
        Assert.AreEqual(6u, imovel.Id);
        Assert.AreEqual("P", imovel.Status);
    }

    [TestMethod]
    public void GetDoProprietario_QuandoImovelNaoPertenceAPessoa_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.GetDoProprietario(6, 2);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void GetDoProprietario_QuandoImovelNaoExiste_DeveRetornarNulo()
    {
        // Act
        var imovel = servicoImovel.GetDoProprietario(999, 1);

        // Assert
        Assert.IsNull(imovel);
    }

    [TestMethod]
    public void Create_QuandoLimiteDoPlanoFoiAtingido_DeveLancarServiceException()
    {
        // Arrange: Maria já tem 6 anúncios e o plano Básico permite 1 (RN06)
        var quantidade = contexto.Imovels.Count();
        var imovel = NovoImovel(1);

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Create(imovel));

        // Assert
        Assert.AreEqual("O plano Básico permite no máximo 1 imóvel(is) anunciado(s).", excecao.Message);
        Assert.AreEqual(quantidade, contexto.Imovels.Count());
    }

    [TestMethod]
    public void Create_QuandoAssinaturaAmpliaOLimite_DeveCadastrarAcimaDoPlanoBasico()
    {
        // Arrange: a assinatura em vigor vale mais que o Básico (RN06)
        var profissional = new Plano
        {
            Id = 2,
            Nome = "Profissional",
            Valor = 49.90m,
            LimiteImoveisAnunciados = 10,
            Beneficios = "Até 10 imóveis anunciados",
            Status = "A"
        };
        contexto.Planos.Add(profissional);
        contexto.Assinaturas.Add(new Assinatura
        {
            Id = 1,
            DataContratacao = DateTime.Today,
            DataProximaCobranca = DateTime.Today.AddMonths(1),
            Status = "A",
            IdPessoa = 1,
            IdPlano = 2,
            IdPlanoNavigation = profissional
        });
        contexto.SaveChanges();

        // Act
        var id = servicoImovel.Create(NovoImovel(1));

        // Assert
        var criado = servicoImovel.Get(id);
        Assert.IsNotNull(criado);
        Assert.AreEqual(1u, criado.IdPessoaProprietario);
        Assert.AreEqual("P", criado.StatusValidacao);
    }

    [TestMethod]
    public void Edit_QuandoDadosSaoAlterados_DeveGravarOsNovosDadosEManterProprietarioEValidacao()
    {
        // Arrange
        var imovel = servicoImovel.Get(1);
        Assert.IsNotNull(imovel);

        imovel.Nome = "Casa reformada no Centro";
        imovel.Descricao = "Casa com quintal e garagem coberta.";
        imovel.Valor = 1500m;
        imovel.Rua = "Rua Sete de Setembro, 300";
        imovel.IdPessoaProprietario = 2;
        imovel.Status = "V";
        imovel.StatusValidacao = "A";

        // Act
        servicoImovel.Edit(imovel);

        // Assert
        var editado = servicoImovel.Get(1);
        Assert.IsNotNull(editado);
        Assert.AreEqual("Casa reformada no Centro", editado.Nome);
        Assert.AreEqual("Casa com quintal e garagem coberta.", editado.Descricao);
        Assert.AreEqual(1500m, editado.Valor);
        Assert.AreEqual("Rua Sete de Setembro, 300", editado.Rua);
        Assert.AreEqual(1u, editado.IdPessoaProprietario);
        Assert.AreEqual("P", editado.StatusValidacao);
        Assert.AreEqual("D", editado.Status);
        Assert.AreEqual(new DateTime(2026, 7, 21, 14, 30, 0), editado.DataCadastro);
    }

    [TestMethod]
    public void Edit_QuandoStatusInformadoDiverge_DeveManterOStatusOriginal()
    {
        // Arrange: o anúncio 6 está pausado; a edição não pode retomá-lo (RN18)
        var imovel = servicoImovel.Get(6);
        Assert.IsNotNull(imovel);

        imovel.Nome = "Apartamento reformado nos Jardins";
        imovel.Status = "D";

        // Act
        servicoImovel.Edit(imovel);

        // Assert
        var editado = servicoImovel.Get(6);
        Assert.IsNotNull(editado);
        Assert.AreEqual("Apartamento reformado nos Jardins", editado.Nome);
        Assert.AreEqual("P", editado.Status);
        Assert.AreEqual("A", editado.StatusValidacao);
    }

    [TestMethod]
    public void Edit_QuandoImovelNaoExiste_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoImovel.Edit(new Imovel { Id = 999 }));

        // Assert
        Assert.AreEqual("Imóvel não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void Delete_QuandoNaoHaHistoricoDeAluguel_DeveExcluirOAnuncio()
    {
        // Act
        servicoImovel.Delete(4);

        // Assert
        Assert.IsNull(servicoImovel.Get(4));
    }

    [TestMethod]
    public void Delete_QuandoHaHistoricoDeAluguel_DeveLancarServiceExceptionEManterOAnuncio()
    {
        // Arrange
        contexto.Aluguels.Add(new Aluguel
        {
            Id = 1,
            DiaPagamento = 10,
            Valor = 1200m,
            Status = "A",
            IdImovel = 1,
            IdPessoaInquilino = 2
        });
        contexto.SaveChanges();

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Delete(1));

        // Assert
        Assert.AreEqual("Não é possível excluir um imóvel com histórico de aluguel.", excecao.Message);
        Assert.IsNotNull(servicoImovel.Get(1));
    }

    [TestMethod]
    public void GetByProprietario_QuandoProprietarioTemAnuncios_DeveRetornarSomenteOsDele()
    {
        // Act
        var imoveis = servicoImovel.GetByProprietario(1).ToList();

        // Assert
        Assert.HasCount(6, imoveis);
        Assert.IsTrue(imoveis.All(imovel => imovel.IdPessoaProprietario == 1));
        CollectionAssert.AreEquivalent(
            new uint[] { 1, 2, 3, 4, 5, 6 },
            imoveis.Select(imovel => imovel.Id).ToList());
    }

    [TestMethod]
    public void GetByProprietario_QuandoProprietarioNaoTemAnuncios_DeveRetornarColecaoVazia()
    {
        // Act
        var imoveis = servicoImovel.GetByProprietario(2).ToList();

        // Assert
        Assert.IsNotNull(imoveis);
        Assert.IsEmpty(imoveis);
    }

    [TestMethod]
    public void Pause_QuandoAnuncioDisponivel_DeveMudarStatusParaPausado()
    {
        // Act
        servicoImovel.Pause(3, true);

        // Assert
        var imovel = servicoImovel.Get(3);
        Assert.IsNotNull(imovel);
        Assert.AreEqual("P", imovel.Status);
    }

    [TestMethod]
    public void Pause_QuandoAnuncioPausado_DeveVoltarParaDisponivel()
    {
        // Act
        servicoImovel.Pause(6, false);

        // Assert
        var imovel = servicoImovel.Get(6);
        Assert.IsNotNull(imovel);
        Assert.AreEqual("D", imovel.Status);
    }

    [TestMethod]
    public void Pause_QuandoImovelNaoExiste_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Pause(999, true));

        // Assert
        Assert.AreEqual("Imóvel não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void Pause_QuandoImovelAlugado_DeveLancarServiceExceptionEManterOStatus()
    {
        // Arrange
        var alugado = contexto.Imovels.Find(5u)!;
        alugado.Status = "A";
        contexto.SaveChanges();

        // Act
        var aoPausar = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Pause(5, true));
        var aoRetomar = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Pause(5, false));

        // Assert
        Assert.AreEqual("Não é possível pausar um imóvel nesta situação.", aoPausar.Message);
        Assert.AreEqual("Não é possível retomar um imóvel nesta situação.", aoRetomar.Message);
        Assert.AreEqual("A", servicoImovel.Get(5)!.Status);
    }

    [TestMethod]
    public void Pause_QuandoImovelVendido_DeveLancarServiceException()
    {
        // Arrange
        var vendido = contexto.Imovels.Find(5u)!;
        vendido.Status = "V";
        contexto.SaveChanges();

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Pause(5, true));

        // Assert
        Assert.AreEqual("Não é possível pausar um imóvel nesta situação.", excecao.Message);
        Assert.AreEqual("V", servicoImovel.Get(5)!.Status);
    }

    [TestMethod]
    public void Pause_QuandoAnuncioJaEstaPausado_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Pause(6, true));

        // Assert
        Assert.AreEqual("Não é possível pausar um imóvel nesta situação.", excecao.Message);
        Assert.AreEqual("P", servicoImovel.Get(6)!.Status);
    }

    [TestMethod]
    public void Pause_QuandoAnuncioDisponivelERetomado_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Pause(3, false));

        // Assert
        Assert.AreEqual("Não é possível retomar um imóvel nesta situação.", excecao.Message);
        Assert.AreEqual("D", servicoImovel.Get(3)!.Status);
    }

    [TestMethod]
    public void GetByFiltro_QuandoAnuncioEPausado_NaoDeveAparecerNaBuscaPublica()
    {
        // Arrange
        var antes = servicoImovel.GetByFiltro(new ImovelFiltroDTO { Termo = "Apartamento 2 quartos" }).Itens.ToList();
        Assert.HasCount(1, antes);
        Assert.AreEqual(5u, antes[0].Id);

        // Act
        servicoImovel.Pause(5, true);

        // Assert
        var depois = servicoImovel.GetByFiltro(new ImovelFiltroDTO { Termo = "Apartamento 2 quartos" }).Itens.ToList();
        Assert.IsNotNull(depois);
        Assert.IsEmpty(depois);
        Assert.IsNull(servicoImovel.GetPublico(5));
    }

    [TestMethod]
    public void Create_QuandoCepTemMascara_DeveGravarSoOsNumeros()
    {
        // Arrange
        var imovel = NovoImovel(2);
        imovel.Cep = "49500-000";

        // Act
        var id = servicoImovel.Create(imovel);

        // Assert
        Assert.AreEqual("49500000", servicoImovel.Get(id)?.Cep);
    }

    [TestMethod]
    public void Edit_QuandoCepTemMascara_DeveGravarSoOsNumeros()
    {
        // Arrange
        var imovel = servicoImovel.Get(1);
        Assert.IsNotNull(imovel);
        imovel.Cep = "49506-036";

        // Act
        servicoImovel.Edit(imovel);

        // Assert
        Assert.AreEqual("49506036", servicoImovel.Get(1)?.Cep);
    }

    [TestMethod]
    public void Create_QuandoFotosSaoValidas_DeveGravarNaOrdemInformada()
    {
        // Arrange
        var imovel = NovoImovel(2);
        imovel.FotoImovels = new List<FotoImovel>
        {
            new FotoImovel { Arquivo = Jpeg(), ArquivoMiniatura = Jpeg(16) },
            new FotoImovel { Arquivo = Png() },
            new FotoImovel { Arquivo = Jpeg() }
        };

        // Act
        var id = servicoImovel.Create(imovel);

        // Assert
        var fotos = servicoImovel.GetFotos(id).ToList();
        Assert.HasCount(3, fotos);
        CollectionAssert.AreEqual(
            new uint[] { 1, 2, 3 },
            fotos.Select(foto => foto.OrdemExibicao).ToList());
        Assert.IsTrue(fotos.All(foto => foto.IdImovel == id));
        Assert.IsNotNull(fotos[0].ArquivoMiniatura);
        Assert.IsNull(fotos[1].ArquivoMiniatura);
    }

    [TestMethod]
    public void Create_QuandoFotoNaoEhJpegNemPng_DeveLancarServiceExceptionENaoGravarOImovel()
    {
        // Arrange
        var imovel = NovoImovel(2);
        imovel.FotoImovels = new List<FotoImovel>
        {
            new FotoImovel { Arquivo = new byte[] { 0x47, 0x49, 0x46, 0x38 } }
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Create(imovel));

        // Assert
        Assert.AreEqual("A foto deve ser um arquivo JPEG ou PNG.", excecao.Message);
        Assert.IsEmpty(servicoImovel.GetByProprietario(2));
    }

    [TestMethod]
    public void Create_QuandoFotoExcedeOTamanhoMaximo_DeveLancarServiceException()
    {
        // Arrange
        var imovel = NovoImovel(2);
        imovel.FotoImovels = new List<FotoImovel> { new FotoImovel { Arquivo = Jpeg(5 * 1024 * 1024 + 1) } };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Create(imovel));

        // Assert
        Assert.AreEqual("A foto deve ter no máximo 5 MB.", excecao.Message);
        Assert.IsEmpty(servicoImovel.GetByProprietario(2));
    }

    [TestMethod]
    public void Create_QuandoFotoEstaVazia_DeveLancarServiceException()
    {
        // Arrange
        var imovel = NovoImovel(2);
        imovel.FotoImovels = new List<FotoImovel> { new FotoImovel { Arquivo = Array.Empty<byte>() } };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Create(imovel));

        // Assert
        Assert.AreEqual("A foto enviada está vazia.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoMiniaturaNaoEhImagem_DeveLancarServiceException()
    {
        // Arrange
        var imovel = NovoImovel(2);
        imovel.FotoImovels = new List<FotoImovel>
        {
            new FotoImovel { Arquivo = Jpeg(), ArquivoMiniatura = new byte[] { 1, 2, 3, 4 } }
        };

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servicoImovel.Create(imovel));

        // Assert
        Assert.AreEqual("A miniatura da foto deve ser um arquivo JPEG ou PNG.", excecao.Message);
    }

    [TestMethod]
    public void Edit_QuandoFotosSaoInformadas_DeveRemoverAsAusentesManterAOrdemEIncluirAsNovas()
    {
        // Arrange
        var id = servicoImovel.Create(ImovelComFotos(2));
        var fotos = servicoImovel.GetFotos(id).ToList();
        var imovel = servicoImovel.Get(id)!;
        imovel.Nome = "Kitnet com fotos novas";

        var mantida = fotos[2];
        var primeira = fotos[0];

        // Act
        servicoImovel.Edit(imovel, new List<FotoImovel>
        {
            new FotoImovel { Id = mantida.Id },
            new FotoImovel { Arquivo = Png() },
            new FotoImovel { Id = primeira.Id, Arquivo = Jpeg(40) }
        });

        // Assert
        var editado = servicoImovel.Get(id);
        var atuais = servicoImovel.GetFotos(id).ToList();

        Assert.IsNotNull(editado);
        Assert.AreEqual("Kitnet com fotos novas", editado.Nome);
        Assert.HasCount(3, atuais);
        Assert.AreEqual(mantida.Id, atuais[0].Id);
        Assert.AreEqual(1u, atuais[0].OrdemExibicao);
        Assert.AreNotEqual(mantida.Id, atuais[1].Id);
        Assert.AreNotEqual(primeira.Id, atuais[1].Id);
        Assert.AreEqual(2u, atuais[1].OrdemExibicao);
        Assert.AreEqual(primeira.Id, atuais[2].Id);
        Assert.AreEqual(3u, atuais[2].OrdemExibicao);
        Assert.HasCount(40, atuais[2].Arquivo);
        Assert.IsFalse(contexto.FotoImovels.Any(foto => foto.Id == fotos[1].Id));
    }

    [TestMethod]
    public void Edit_QuandoColecaoDeFotosVazia_DeveRemoverTodasAsFotos()
    {
        // Arrange
        var id = servicoImovel.Create(ImovelComFotos(2));
        var imovel = servicoImovel.Get(id)!;

        // Act
        servicoImovel.Edit(imovel, new List<FotoImovel>());

        // Assert
        Assert.IsNotNull(servicoImovel.Get(id));
        Assert.IsEmpty(servicoImovel.GetFotos(id));
    }

    [TestMethod]
    public void Edit_QuandoFotosNaoSaoInformadas_DeveManterAsFotosGravadas()
    {
        // Arrange
        var id = servicoImovel.Create(ImovelComFotos(2));
        var imovel = servicoImovel.Get(id)!;
        imovel.Nome = "Kitnet mobiliada e reformada";

        // Act
        servicoImovel.Edit(imovel);

        // Assert
        Assert.AreEqual("Kitnet mobiliada e reformada", servicoImovel.Get(id)!.Nome);
        Assert.HasCount(3, servicoImovel.GetFotos(id));
    }

    [TestMethod]
    public void Edit_QuandoFotoNaoPertenceAoImovel_DeveLancarServiceException()
    {
        // Arrange
        var id = servicoImovel.Create(ImovelComFotos(2));
        var outro = NovoImovel(2);
        outro.Id = 30;
        outro.Nome = "Outro anúncio";
        outro.Status = "D";
        outro.StatusValidacao = "P";
        outro.DataCadastro = new DateTime(2026, 8, 1);
        contexto.Imovels.Add(outro);
        contexto.FotoImovels.Add(new FotoImovel
        {
            Id = 90,
            Arquivo = Jpeg(),
            OrdemExibicao = 1,
            IdImovel = 30
        });
        contexto.SaveChanges();

        var imovel = servicoImovel.Get(id)!;

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servicoImovel.Edit(imovel, new List<FotoImovel> { new FotoImovel { Id = 90 } }));

        // Assert
        Assert.AreEqual("Foto não encontrada.", excecao.Message);
        Assert.HasCount(3, servicoImovel.GetFotos(id));
    }

    [TestMethod]
    public void Delete_QuandoImovelTemFotos_DeveExcluirOAnuncioEAsFotos()
    {
        // Arrange
        var id = servicoImovel.Create(ImovelComFotos(2));
        Assert.HasCount(3, servicoImovel.GetFotos(id));

        // Act
        servicoImovel.Delete(id);

        // Assert
        Assert.IsNull(servicoImovel.Get(id));
        Assert.IsEmpty(servicoImovel.GetFotos(id));
        Assert.IsFalse(contexto.FotoImovels.Any(foto => foto.IdImovel == id));
    }

    [TestMethod]
    public void GetMiniatura_QuandoAPrimeiraFotoTemArquivoReduzido_DeveDevolverSomenteEle()
    {
        // Arrange
        var imovel = NovoImovel(2);
        var reduzida = Jpeg(16);
        imovel.FotoImovels = new List<FotoImovel>
        {
            new FotoImovel { Arquivo = Jpeg(), ArquivoMiniatura = reduzida },
            new FotoImovel { Arquivo = Png(), ArquivoMiniatura = Jpeg(20) }
        };

        // Act
        var id = servicoImovel.Create(imovel);
        var miniatura = servicoImovel.GetMiniatura(id);
        var ids = servicoImovel.GetIdsFotos(id).ToList();
        var comMiniatura = servicoImovel.GetImoveisComMiniatura(new[] { id, 1u }).ToList();

        // Assert
        CollectionAssert.AreEqual(reduzida, miniatura);
        Assert.HasCount(2, ids);
        CollectionAssert.AreEqual(reduzida, servicoImovel.GetFoto(ids[0])!.ArquivoMiniatura);
        Assert.IsTrue(comMiniatura.Contains(id));
        Assert.IsFalse(comMiniatura.Contains(1u));
        Assert.IsNull(servicoImovel.GetMiniatura(1));
        Assert.IsNull(servicoImovel.GetFoto(0));
    }

    [TestMethod]
    public void GetMiniatura_QuandoNenhumaFotoTemArquivoReduzido_DeveDevolverNulo()
    {
        // Arrange
        var id = servicoImovel.Create(ImovelComFotos(2));

        // Act
        var miniatura = servicoImovel.GetMiniatura(id);
        var comMiniatura = servicoImovel.GetImoveisComMiniatura(new[] { id }).ToList();

        // Assert
        Assert.IsNull(miniatura);
        Assert.IsEmpty(comMiniatura);
        Assert.HasCount(3, servicoImovel.GetIdsFotos(id));
        Assert.IsEmpty(servicoImovel.GetImoveisComMiniatura(Array.Empty<uint>()));
    }

    [TestMethod]
    public void GetByFiltro_QuandoHaMaisImoveisQueOTamanhoDaPagina_DeveRetornarAPaginaEOTotal()
    {
        // Arrange
        for (uint id = 10; id <= 14; id++)
        {
            contexto.Imovels.Add(new Imovel
            {
                Id = id,
                Nome = $"Casa {id}",
                Tipo = "C",
                Rua = "Rua A",
                Bairro = "Centro",
                Cep = "49500000",
                Cidade = "Itabaiana",
                Estado = "Sergipe",
                Valor = 1000m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                DataCadastro = new DateTime(2026, 8, 1).AddDays(id),
                IdPessoaProprietario = 1
            });
        }
        contexto.SaveChanges();

        var filtro = new ImovelFiltroDTO { Pagina = 1, TamanhoPagina = 3 };

        // Act
        var primeira = servicoImovel.GetByFiltro(filtro);
        filtro.Pagina = 2;
        var segunda = servicoImovel.GetByFiltro(filtro);
        filtro.Pagina = 3;
        var terceira = servicoImovel.GetByFiltro(filtro);

        // Assert
        Assert.AreEqual(7, primeira.Total);
        Assert.AreEqual(3, primeira.TamanhoPagina);
        Assert.AreEqual(1, primeira.Pagina);
        CollectionAssert.AreEqual(
            new uint[] { 14, 13, 12 },
            primeira.Itens.Select(imovel => imovel.Id).ToList());

        Assert.AreEqual(7, segunda.Total);
        CollectionAssert.AreEqual(
            new uint[] { 11, 10, 5 },
            segunda.Itens.Select(imovel => imovel.Id).ToList());

        Assert.AreEqual(7, terceira.Total);
        CollectionAssert.AreEqual(
            new uint[] { 3 },
            terceira.Itens.Select(imovel => imovel.Id).ToList());
    }

    [TestMethod]
    public void GetByFiltro_QuandoTrocaDePagina_DeveManterOsFiltros()
    {
        // Arrange
        contexto.Imovels.AddRange(
            new Imovel
            {
                Id = 20,
                Nome = "Apartamento novo nos Jardins",
                Tipo = "A",
                QuantidadeQuartos = 2,
                Rua = "Rua das Acácias, 10",
                Bairro = "Jardins",
                Cep = "49025000",
                Cidade = "Aracaju",
                Estado = "Sergipe",
                Valor = 1600m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                DataCadastro = new DateTime(2026, 9, 1),
                IdPessoaProprietario = 1
            },
            new Imovel
            {
                Id = 21,
                Nome = "Apartamento antigo nos Jardins",
                Tipo = "A",
                QuantidadeQuartos = 2,
                Rua = "Rua das Acácias, 20",
                Bairro = "Jardins",
                Cep = "49025000",
                Cidade = "Aracaju",
                Estado = "Sergipe",
                Valor = 1300m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                DataCadastro = new DateTime(2026, 8, 1),
                IdPessoaProprietario = 1
            },
            new Imovel
            {
                Id = 22,
                Nome = "Casa nos Jardins",
                Tipo = "C",
                Rua = "Rua das Acácias, 30",
                Bairro = "Jardins",
                Cep = "49025000",
                Cidade = "Aracaju",
                Estado = "Sergipe",
                Valor = 2000m,
                Finalidade = "A",
                Status = "D",
                StatusValidacao = "A",
                DataCadastro = new DateTime(2026, 10, 1),
                IdPessoaProprietario = 1
            });
        contexto.SaveChanges();

        var filtro = new ImovelFiltroDTO
        {
            Localizacao = "Jardins",
            Tipos = new List<string> { "A" },
            Pagina = 2,
            TamanhoPagina = 2
        };

        // Act
        var pagina = servicoImovel.GetByFiltro(filtro);

        // Assert
        Assert.AreEqual(3, pagina.Total);
        Assert.AreEqual(2, pagina.Pagina);
        Assert.HasCount(1, pagina.Itens);
        Assert.IsTrue(pagina.Itens.All(imovel => imovel.Bairro == "Jardins" && imovel.Tipo == "A"));
        Assert.AreEqual(5u, pagina.Itens.First().Id);
    }

    [TestMethod]
    public void GetByFiltro_QuandoPaginaNaoInformada_DeveUsarAPrimeiraPaginaComDezRegistros()
    {
        // Act
        var pagina = servicoImovel.GetByFiltro(new ImovelFiltroDTO());

        // Assert
        Assert.AreEqual(1, pagina.Pagina);
        Assert.AreEqual(ImovelFiltroDTO.TamanhoPaginaPadrao, pagina.TamanhoPagina);
        Assert.AreEqual(2, pagina.Total);
        Assert.HasCount(2, pagina.Itens);
    }

    private static Imovel NovoImovel(uint idPessoa)
    {
        return new Imovel
        {
            Nome = "Kitnet mobiliada no Centro",
            Descricao = "Kitnet com cozinha planejada.",
            Tipo = "S",
            AreaTotal = 28m,
            QuantidadeBanheiros = 1,
            QuantidadeQuartos = 1,
            Rua = "Rua Capitão Mendes, 120",
            Bairro = "Centro",
            Cep = "49500003",
            Cidade = "Itabaiana",
            Estado = "Sergipe",
            Valor = 550m,
            Finalidade = "A",
            IdPessoaProprietario = idPessoa
        };
    }

    private static Imovel ImovelComFotos(uint idPessoa)
    {
        var imovel = NovoImovel(idPessoa);
        imovel.FotoImovels = new List<FotoImovel>
        {
            new FotoImovel { Arquivo = Jpeg() },
            new FotoImovel { Arquivo = Png() },
            new FotoImovel { Arquivo = Jpeg() }
        };
        return imovel;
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