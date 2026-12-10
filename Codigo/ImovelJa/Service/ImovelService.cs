using Core;
using Core.DTO;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Util;

namespace Service
{
    public class ImovelService : IImovelService
    {
        private readonly ImovelJaContext context;

        private const int TamanhoMaximoFoto = 5 * 1024 * 1024;

        public ImovelService(ImovelJaContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Cadastra um novo anúncio de imóvel, que fica pendente de validação pelo administrador,
        /// registrando a data e a hora do envio. As fotos informadas são gravadas na ordem da coleção
        /// </summary>
        /// <param name="imovel">dados do imóvel e, quando houver, as fotos em FotoImovels</param>
        /// <returns>id do imóvel criado</returns>
        /// <exception cref="ServiceException">proprietário não encontrado, limite de imóveis do plano atingido ou foto inválida</exception>
        public uint Create(Imovel imovel)
        {
            if (!context.Pessoas.Any(p => p.Id == imovel.IdPessoaProprietario))
                throw new ServiceException("Proprietário não encontrado.");

            var plano = ObterPlanoAtual(imovel.IdPessoaProprietario);
            int quantidade = context.Imovels.Count(i => i.IdPessoaProprietario == imovel.IdPessoaProprietario);
            if (quantidade >= plano.LimiteImoveisAnunciados)
                throw new ServiceException($"O plano {plano.Nome} permite no máximo {plano.LimiteImoveisAnunciados} imóvel(is) anunciado(s).");

            var fotos = imovel.FotoImovels?.ToList() ?? new List<FotoImovel>();
            ValidarFotos(fotos, true);
            PrepararFotosNovas(fotos);
            imovel.FotoImovels = fotos;

            imovel.Cep = Methods.RemoveNaoNumericos(imovel.Cep);
            imovel.Status = "D";
            imovel.StatusValidacao = "P";
            imovel.DataCadastro = DateTime.Now;

            context.Add(imovel);
            context.SaveChanges();
            return imovel.Id;
        }

        /// <summary>
        /// Edita os dados do anúncio, mantendo o proprietário, o status, a situação de validação e a data de envio.
        /// As fotos já gravadas não são alteradas
        /// </summary>
        /// <param name="imovel">dados do imóvel</param>
        /// <exception cref="ServiceException">imóvel não encontrado</exception>
        public void Edit(Imovel imovel)
        {
            GravarEdicao(imovel, null);
        }

        /// <summary>
        /// Edita os dados do anúncio e substitui as fotos pela coleção informada, na ordem recebida.
        /// Fotos que não vierem na coleção são removidas. Uma coleção vazia remove todas as fotos
        /// </summary>
        /// <param name="imovel">dados do imóvel</param>
        /// <param name="fotos">fotos que devem permanecer, seguidas das fotos novas</param>
        /// <exception cref="ServiceException">imóvel não encontrado, foto não encontrada ou foto inválida</exception>
        public void Edit(Imovel imovel, IEnumerable<FotoImovel> fotos)
        {
            GravarEdicao(imovel, fotos?.ToList() ?? new List<FotoImovel>());
        }

        private void GravarEdicao(Imovel imovel, List<FotoImovel>? fotos)
        {
            var rastreado = context.Imovels.FirstOrDefault(i => i.Id == imovel.Id)
                ?? throw new ServiceException("Imóvel não encontrado.");

            if (fotos != null)
                ValidarAlteracaoDeFotos(imovel.Id, fotos);

            var entrada = context.Entry(rastreado);
            var proprietario = entrada.Property(i => i.IdPessoaProprietario).OriginalValue;
            var status = entrada.Property(i => i.Status).OriginalValue;
            var validacao = entrada.Property(i => i.StatusValidacao).OriginalValue;
            var dataCadastro = entrada.Property(i => i.DataCadastro).OriginalValue;

            rastreado.Nome = imovel.Nome;
            rastreado.Descricao = imovel.Descricao;
            rastreado.Tipo = imovel.Tipo;
            rastreado.AreaTotal = imovel.AreaTotal;
            rastreado.QuantidadeBanheiros = imovel.QuantidadeBanheiros;
            rastreado.QuantidadeQuartos = imovel.QuantidadeQuartos;
            rastreado.QuantidadeVagasGaragem = imovel.QuantidadeVagasGaragem;
            rastreado.AreaCozinha = imovel.AreaCozinha;
            rastreado.AreaSala = imovel.AreaSala;
            rastreado.AreaQuintal = imovel.AreaQuintal;
            rastreado.AreaLavanderia = imovel.AreaLavanderia;
            rastreado.Rua = imovel.Rua;
            rastreado.Complemento = imovel.Complemento;
            rastreado.Bairro = imovel.Bairro;
            rastreado.PontoReferencia = imovel.PontoReferencia;
            rastreado.Cep = Methods.RemoveNaoNumericos(imovel.Cep);
            rastreado.Estado = imovel.Estado;
            rastreado.Cidade = imovel.Cidade;
            rastreado.Valor = imovel.Valor;
            rastreado.Finalidade = imovel.Finalidade;
            rastreado.IdPessoaProprietario = proprietario;
            rastreado.Status = status;
            rastreado.StatusValidacao = validacao;
            rastreado.DataCadastro = dataCadastro;

            if (fotos != null)
                AplicarFotos(imovel.Id, fotos);

            context.SaveChanges();
        }

        /// <summary>
        /// Remove o anúncio do imóvel e as fotos gravadas para ele
        /// </summary>
        /// <param name="id">id do imóvel</param>
        /// <exception cref="ServiceException">imóvel com histórico de aluguel</exception>
        public void Delete(uint id)
        {
            var imovel = context.Imovels.Find(id);
            if (imovel != null)
            {
                if (context.Aluguels.Any(a => a.IdImovel == id))
                    throw new ServiceException("Não é possível excluir um imóvel com histórico de aluguel.");

                var fotos = context.FotoImovels.Where(f => f.IdImovel == id).ToList();
                context.RemoveRange(fotos);
                context.Remove(imovel);
                context.SaveChanges();
            }
        }

        /// <summary>
        /// Busca um imóvel pelo id
        /// </summary>
        /// <param name="id">id do imóvel</param>
        /// <returns>dados do imóvel ou nulo se não for encontrado</returns>
        public Imovel? Get(uint id)
        {
            return context.Imovels.Find(id);
        }

        /// <summary>
        /// Busca as fotos de um imóvel na ordem de exibição
        /// </summary>
        /// <param name="idImovel">id do imóvel</param>
        /// <returns>fotos do imóvel, da primeira para a última</returns>
        public IEnumerable<FotoImovel> GetFotos(uint idImovel)
        {
            return context.FotoImovels
                .AsNoTracking()
                .Where(f => f.IdImovel == idImovel)
                .OrderBy(f => f.OrdemExibicao)
                .ThenBy(f => f.Id);
        }

        /// <summary>
        /// Busca os ids das fotos de um imóvel na ordem de exibição, sem carregar os arquivos
        /// </summary>
        /// <param name="idImovel">id do imóvel</param>
        /// <returns>ids das fotos, da primeira para a última</returns>
        public IEnumerable<uint> GetIdsFotos(uint idImovel)
        {
            return context.FotoImovels
                .AsNoTracking()
                .Where(f => f.IdImovel == idImovel)
                .OrderBy(f => f.OrdemExibicao)
                .ThenBy(f => f.Id)
                .Select(f => f.Id)
                .ToList();
        }

        /// <summary>
        /// Busca uma foto pelo id, com o arquivo para a página de detalhes
        /// </summary>
        /// <param name="id">id da foto</param>
        /// <returns>foto ou nulo se não for encontrada</returns>
        public FotoImovel? GetFoto(uint id)
        {
            return context.FotoImovels.AsNoTracking().FirstOrDefault(f => f.Id == id);
        }

        /// <summary>
        /// Busca o arquivo reduzido da primeira foto do imóvel, para os cards.
        /// Não devolve a foto inteira
        /// </summary>
        /// <param name="idImovel">id do imóvel</param>
        /// <returns>arquivo reduzido ou nulo quando o imóvel não tem miniatura</returns>
        public byte[]? GetMiniatura(uint idImovel)
        {
            return context.FotoImovels
                .AsNoTracking()
                .Where(f => f.IdImovel == idImovel && f.ArquivoMiniatura != null)
                .OrderBy(f => f.OrdemExibicao)
                .ThenBy(f => f.Id)
                .Select(f => f.ArquivoMiniatura)
                .FirstOrDefault();
        }

        /// <summary>
        /// Indica quais dos imóveis informados têm arquivo reduzido para o card
        /// </summary>
        /// <param name="idsImoveis">ids dos imóveis da lista</param>
        /// <returns>ids que possuem miniatura</returns>
        public IEnumerable<uint> GetImoveisComMiniatura(IEnumerable<uint> idsImoveis)
        {
            var ids = idsImoveis?.Where(id => id != 0).Distinct().ToList() ?? new List<uint>();
            if (ids.Count == 0)
                return Array.Empty<uint>();

            return context.FotoImovels
                .AsNoTracking()
                .Where(f => ids.Contains(f.IdImovel) && f.ArquivoMiniatura != null)
                .Select(f => f.IdImovel)
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Retorna um imóvel pelo id, apenas se estiver aprovado e disponível para aluguel ou venda 
        /// </summary>
        /// <param name="id">id do imóvel</param>
        /// <returns>dados do imóvel ou nulo se não for encontrado</returns>
        public Imovel? GetPublico(uint id)
        {
            return AnunciosPublicos()
                .AsNoTracking()
                .FirstOrDefault(i => i.Id == id);
        }

        /// <summary>
        /// Retorna um imóvel pelo id somente se ele pertencer ao proprietário informado
        /// </summary>
        /// <param name="id">id do imóvel</param>
        /// <param name="idPessoa">id do proprietário</param>
        /// <returns>dados do imóvel ou nulo se não pertencer à pessoa</returns>
        public Imovel? GetDoProprietario(uint id, uint idPessoa)
        {
            return context.Imovels
                .AsNoTracking()
                .FirstOrDefault(i => i.Id == id && i.IdPessoaProprietario == idPessoa);
        }

        /// <summary>
        /// Busca todos os imóveis cadastrados
        /// </summary>
        /// <returns>lista de imóveis</returns>
        public IEnumerable<Imovel> GetAll()
        {
            return context.Imovels.AsNoTracking();
        }

        /// <summary>
        /// Busca os imóveis de um proprietário
        /// </summary>
        /// <param name="idPessoa">id do proprietário</param>
        /// <returns>lista de imóveis do proprietário</returns>
        public IEnumerable<Imovel> GetByProprietario(uint idPessoa)
        {
            return context.Imovels.Where(i => i.IdPessoaProprietario == idPessoa).AsNoTracking();
        }

        /// <summary>
        /// Busca os imóveis por situação de validação (P = pendente, A = aprovado, R = reprovado)
        /// </summary>
        /// <param name="statusValidacao">código da situação de validação</param>
        /// <returns>lista de imóveis na situação informada</returns>
        public IEnumerable<Imovel> GetByValidacao(string statusValidacao)
        {
            return context.Imovels.Where(i => i.StatusValidacao == statusValidacao).AsNoTracking();
        }

        /// <summary>
        /// Aprova ou reprova um anúncio pendente de validação
        /// </summary>
        /// <param name="id">id do imóvel</param>
        /// <param name="aprovado">verdadeiro para aprovar, falso para reprovar</param>
        /// <exception cref="ServiceException">imóvel não encontrado ou anúncio não está pendente</exception>
        public void Approve(uint id, bool aprovado)
        {
            var imovel = context.Imovels.Find(id)
                ?? throw new ServiceException("Imóvel não encontrado.");

            if (imovel.StatusValidacao != "P")
                throw new ServiceException("Somente anúncios pendentes podem ser validados.");

            imovel.StatusValidacao = aprovado ? "A" : "R";
            context.SaveChanges();
        }

        /// <summary>
        /// Pausa um anúncio disponível ou retoma um anúncio pausado (RN18).
        /// Pausado, o anúncio deixa de aparecer na busca pública
        /// </summary>
        /// <param name="id">id do imóvel</param>
        /// <param name="pausado">verdadeiro para pausar, falso para retomar</param>
        /// <exception cref="ServiceException">imóvel não encontrado ou em situação que não permite a ação</exception>
        public void Pause(uint id, bool pausado)
        {
            var imovel = context.Imovels.Find(id)
                ?? throw new ServiceException("Imóvel não encontrado.");

            if (pausado)
            {
                if (imovel.Status != "D")
                    throw new ServiceException("Não é possível pausar um imóvel nesta situação.");

                imovel.Status = "P";
            }
            else
            {
                if (imovel.Status != "P")
                    throw new ServiceException("Não é possível retomar um imóvel nesta situação.");

                imovel.Status = "D";
            }

            context.SaveChanges();
        }

        /// <summary>
        /// Obtém o plano em vigor do proprietário: o da assinatura ativa, ou cancelada ainda dentro do período pago,
        /// e o plano Básico quando não houver assinatura em vigor
        /// </summary>
        /// <param name="idPessoa">id do proprietário</param>
        /// <returns>plano em vigor</returns>
        /// <exception cref="ServiceException">plano Básico não cadastrado</exception>
        private Plano ObterPlanoAtual(uint idPessoa)
        {
            var assinatura = context.Assinaturas
                .Include(a => a.IdPlanoNavigation)
                .AsNoTracking()
                .FirstOrDefault(a => a.IdPessoa == idPessoa
                                  && (a.Status == "A" || a.DataProximaCobranca >= DateTime.Today));

            if (assinatura != null)
                return assinatura.IdPlanoNavigation;

            return context.Planos.AsNoTracking().FirstOrDefault(p => p.Nome == "Básico")
                ?? throw new ServiceException("Plano Básico não cadastrado.");
        }

        /// <summary>
        /// Retorna apenas os anúncios aprovados e disponíveis, para uso interno do serviço
        /// </summary>
        /// <returns>coleção de imóveis aprovados e disponíveis</returns>
        private IQueryable<Imovel> AnunciosPublicos()
        {
            return context.Imovels.Where(i => i.StatusValidacao == "A" && i.Status == "D");
        }

        /// <summary>
        /// Busca os imoveis disponíveis para aluguel ou venda, de acordo com os critérios informados no filtro, 
        /// não incluindo imóveis que não estão aprovados ou que já foram alugados ou vendidos.
        /// A página usa Skip e Take, ordenada do cadastro mais recente para o mais antigo
        /// </summary>
        /// <param name="filtro">filtro de busca, com a página e o tamanho da página</param>
        /// <returns>página de imóveis que atendem aos critérios e o total de registros</returns>
        public PaginaDTO<Imovel> GetByFiltro(ImovelFiltroDTO filtro)
        {
            var consulta = AnunciosPublicos();  

            if (!string.IsNullOrEmpty(filtro.Termo))
            {
                consulta = consulta.Where(i => i.Nome.Contains(filtro.Termo) || (i.Descricao != null && i.Descricao.Contains(filtro.Termo)));
            }

            var local = filtro.Localizacao?.Trim();
            if (!string.IsNullOrWhiteSpace(local))
            {
                consulta = consulta.Where(i => i.Bairro.Contains(local)
                                            || i.Cidade.Contains(local)
                                            || i.Estado.Contains(local));
            }

            if (filtro.Tipos != null && filtro.Tipos.Any())
            {
                consulta = consulta.Where(i => filtro.Tipos.Contains(i.Tipo));
            }

            if (filtro.ValorMinimo.HasValue)
            {
                consulta = consulta.Where(i => i.Valor >= filtro.ValorMinimo.Value);
            }

            if (filtro.ValorMaximo.HasValue)
            {
                consulta = consulta.Where(i => i.Valor <= filtro.ValorMaximo.Value);
            }

            if (filtro.QuantidadeQuartos.HasValue)
            {
                consulta = consulta.Where(i => i.QuantidadeQuartos == filtro.QuantidadeQuartos.Value);
            }
            
            if (filtro.AreaMinima.HasValue)
            {
                consulta = consulta.Where(i => i.AreaTotal >= filtro.AreaMinima.Value);
            }

            if (filtro.AreaMaxima.HasValue)
            {
                consulta = consulta.Where(i => i.AreaTotal <= filtro.AreaMaxima.Value);
            }

            int pagina = filtro.Pagina < ImovelFiltroDTO.PaginaPadrao
                ? ImovelFiltroDTO.PaginaPadrao
                : filtro.Pagina;
            int tamanho = filtro.TamanhoPagina < 1
                ? ImovelFiltroDTO.TamanhoPaginaPadrao
                : filtro.TamanhoPagina;
            if (tamanho > ImovelFiltroDTO.TamanhoPaginaMaximo)
                tamanho = ImovelFiltroDTO.TamanhoPaginaMaximo;

            int total = consulta.Count();
            var itens = consulta
                .OrderByDescending(i => i.DataCadastro)
                .ThenByDescending(i => i.Id)
                .Skip((pagina - 1) * tamanho)
                .Take(tamanho)
                .AsNoTracking();

            return new PaginaDTO<Imovel>
            {
                Itens = itens,
                Total = total,
                Pagina = pagina,
                TamanhoPagina = tamanho
            };
        }

        private static void PrepararFotosNovas(List<FotoImovel> fotos)
        {
            uint ordem = 1;
            foreach (var foto in fotos)
            {
                foto.Id = 0;
                foto.IdImovelNavigation = null!;
                foto.OrdemExibicao = ordem++;
            }
        }

        private void ValidarAlteracaoDeFotos(uint idImovel, List<FotoImovel> fotos)
        {
            ValidarFotos(fotos, false);

            var ids = fotos.Where(f => f.Id != 0).Select(f => f.Id).ToList();
            if (ids.Count != ids.Distinct().Count())
                throw new ServiceException("Foto não encontrada.");

            if (ids.Count == 0)
                return;

            var existentes = context.FotoImovels
                .AsNoTracking()
                .Where(f => ids.Contains(f.Id))
                .Select(f => new { f.Id, f.IdImovel })
                .ToList();

            if (existentes.Count != ids.Count || existentes.Any(f => f.IdImovel != idImovel))
                throw new ServiceException("Foto não encontrada.");
        }

        private void AplicarFotos(uint idImovel, List<FotoImovel> fotos)
        {
            var atuais = context.FotoImovels.Where(f => f.IdImovel == idImovel).ToList();
            var idsMantidos = fotos.Where(f => f.Id != 0).Select(f => f.Id).ToHashSet();
            context.RemoveRange(atuais.Where(f => !idsMantidos.Contains(f.Id)));

            uint ordem = 1;
            foreach (var foto in fotos)
            {
                foto.OrdemExibicao = ordem++;
                foto.IdImovel = idImovel;
                foto.IdImovelNavigation = null!;

                if (foto.Id == 0)
                {
                    context.Add(foto);
                    continue;
                }

                var existente = atuais.First(f => f.Id == foto.Id);
                existente.OrdemExibicao = foto.OrdemExibicao;
                if (foto.Arquivo is { Length: > 0 })
                {
                    existente.Arquivo = foto.Arquivo;
                    existente.ArquivoMiniatura = foto.ArquivoMiniatura;
                }
            }
        }

        /// <summary>
        /// Confere o conteúdo da imagem pelos primeiros bytes, como no validador de arquivos do Util
        /// </summary>
        private static void ValidarFotos(IEnumerable<FotoImovel> fotos, bool exigirArquivo)
        {
            foreach (var foto in fotos)
            {
                var arquivo = foto.Arquivo;
                if (arquivo == null || arquivo.Length == 0)
                {
                    if (exigirArquivo || foto.Id == 0)
                        throw new ServiceException("A foto enviada está vazia.");
                }
                else
                {
                    ValidarArquivoDeFoto(arquivo, "A foto");
                }

                if (foto.ArquivoMiniatura is { Length: > 0 })
                    ValidarArquivoDeFoto(foto.ArquivoMiniatura, "A miniatura da foto");
            }
        }

        private static void ValidarArquivoDeFoto(byte[] arquivo, string nome)
        {
            if (arquivo.Length > TamanhoMaximoFoto)
                throw new ServiceException($"{nome} deve ter no máximo 5 MB.");

            if (Methods.IdentificarTipoArquivo(arquivo) is not (TipoArquivo.Jpg or TipoArquivo.Png))
                throw new ServiceException($"{nome} deve ser um arquivo JPEG ou PNG.");
        }
    }
}
