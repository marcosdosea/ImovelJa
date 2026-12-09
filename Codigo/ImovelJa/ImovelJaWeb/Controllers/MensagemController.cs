using Core;
using Core.DTO;
using Core.Service;
using ImovelJaWeb.Helpers;
using ImovelJaWeb.Mappers;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaWeb.Controllers
{
    [Authorize]
    public class MensagemController : Controller
    {
        public const string ChaveHistorico = "Historico";
        public const string ChaveIdImovel = "IdImovel";
        public const string ChaveNomeImovel = "NomeImovel";
        public const string ChaveConversas = "Conversas";
        public const string ChaveNomeDestinatario = "NomeDestinatario";
        public const string ChaveConversaAberta = "ConversaAberta";

        private readonly IMensagemService mensagemService;
        private readonly IImovelService imovelService;
        private readonly IPessoaService pessoaService;
        private readonly IPessoaLogada pessoaLogada;

        public MensagemController(
            IMensagemService mensagemService,
            IImovelService imovelService,
            IPessoaService pessoaService,
            IPessoaLogada pessoaLogada)
        {
            this.mensagemService = mensagemService;
            this.imovelService = imovelService;
            this.pessoaService = pessoaService;
            this.pessoaLogada = pessoaLogada;
        }

        // GET: MensagemController/Get?idImovel=1&idDestinatario=2
        public ActionResult Get(uint idImovel, uint? idDestinatario = null)
        {
            var modelo = Montar(idImovel, pessoaLogada.GetIdPessoa() ?? 0, idDestinatario ?? 0, null);
            return View(modelo);
        }

        // POST: MensagemController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(MensagemViewModel mensagem, uint? idImovel)
        {
            // Quem envia é sempre a pessoa logada
            mensagem.IdPessoaEnviou = pessoaLogada.GetIdPessoa() ?? 0;

            if (!ModelState.IsValid)
                return View(nameof(Get), Montar(idImovel ?? 0, mensagem.IdPessoaEnviou, mensagem.IdPessoaRecebeu, mensagem));

            try
            {
                var entidade = MensagemMapper.ToEntity(mensagem);
                entidade.IdImovel = idImovel is > 0 ? idImovel : null;
                mensagemService.Create(entidade);
            }
            catch (ServiceException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(nameof(Get), Montar(idImovel ?? 0, mensagem.IdPessoaEnviou, mensagem.IdPessoaRecebeu, mensagem));
            }

            return RedirectToAction(nameof(Get), new
            {
                idImovel,
                idDestinatario = mensagem.IdPessoaRecebeu
            });
        }

        private MensagemViewModel Montar(uint idImovel, uint idPessoa, uint idDestinatario, MensagemViewModel? enviada)
        {
            var imovel = idImovel == 0 ? null : imovelService.Get(idImovel);
            var destinatario = idDestinatario != 0
                ? idDestinatario
                : enviada?.IdPessoaRecebeu ?? 0;

            if (destinatario == 0 && imovel != null && imovel.IdPessoaProprietario != idPessoa)
                destinatario = imovel.IdPessoaProprietario;

            if (destinatario == idPessoa)
                destinatario = 0;

            uint? idConversa = idImovel == 0 ? null : idImovel;
            if (idPessoa != 0 && destinatario != 0)
                mensagemService.MarcarComoLidas(idPessoa, destinatario, idConversa);

            var conversas = idPessoa == 0
                ? new List<ConversaDTO>()
                : (mensagemService.GetConversas(idPessoa) ?? Enumerable.Empty<ConversaDTO>()).ToList();

            if (destinatario != 0 && !conversas.Any(conversa => conversa.IdPessoa == destinatario && conversa.IdImovel == idConversa))
            {
                conversas.Add(new ConversaDTO
                {
                    IdPessoa = destinatario,
                    IdImovel = idConversa
                });
            }

            var pessoas = BuscarPessoas(conversas.Select(conversa => conversa.IdPessoa).Append(idPessoa));
            var nomesImoveis = new Dictionary<uint, string?>();
            if (imovel != null)
                nomesImoveis[imovel.Id] = imovel.Nome;

            ViewData[ChaveIdImovel] = imovel?.Id;
            ViewData[ChaveNomeImovel] = imovel?.Nome;
            ViewData[ChaveNomeDestinatario] = Nome(pessoas, destinatario);
            ViewData[ChaveConversaAberta] = destinatario != 0;
            ViewData[ChaveHistorico] = Historico(idPessoa, destinatario, idConversa);
            ViewData[ChaveConversas] = MontarConversas(conversas, pessoas, nomesImoveis, idPessoa, destinatario, idConversa);

            if (enviada != null)
            {
                enviada.IdPessoaRecebeu = destinatario;
                return enviada;
            }

            return new MensagemViewModel
            {
                IdPessoaEnviou = idPessoa,
                IdPessoaRecebeu = destinatario
            };
        }

        private List<MensagemViewModel> Historico(uint idPessoa, uint destinatario, uint? idImovel)
        {
            return (mensagemService.GetConversa(idPessoa, destinatario, idImovel) ?? Enumerable.Empty<Mensagem>())
                .Select(mensagem =>
                {
                    var item = MensagemMapper.ToViewModel(mensagem);
                    item.Enviada = mensagem.IdPessoaEnviou == idPessoa;
                    return item;
                })
                .ToList();
        }

        private Dictionary<uint, Pessoa> BuscarPessoas(IEnumerable<uint> ids)
        {
            var pessoas = new Dictionary<uint, Pessoa>();

            foreach (var id in ids.Distinct())
            {
                if (id == 0)
                    continue;

                var pessoa = pessoaService.Get(id);
                if (pessoa != null)
                    pessoas[id] = pessoa;
            }

            return pessoas;
        }

        private List<ConversaItemViewModel> MontarConversas(
            List<ConversaDTO> conversas,
            Dictionary<uint, Pessoa> pessoas,
            Dictionary<uint, string?> nomesImoveis,
            uint idPessoa,
            uint destinatario,
            uint? idConversa)
        {
            return conversas
                .Where(conversa => conversa.IdPessoa != 0 && conversa.IdPessoa != idPessoa)
                .Select(conversa => new ConversaItemViewModel
                {
                    IdPessoa = conversa.IdPessoa,
                    IdImovel = conversa.IdImovel,
                    Nome = Nome(pessoas, conversa.IdPessoa),
                    NomeImovel = NomeDoImovel(conversa.IdImovel, nomesImoveis),
                    Texto = conversa.Texto ?? string.Empty,
                    DataEnvio = conversa.DataEnvio,
                    QuantidadeNaoLidas = conversa.QuantidadeNaoLidas,
                    Ativa = conversa.IdPessoa == destinatario && conversa.IdImovel == idConversa
                })
                .OrderByDescending(conversa => conversa.Ativa)
                .ThenByDescending(conversa => conversa.DataEnvio ?? DateTime.MinValue)
                .ToList();
        }

        private string? NomeDoImovel(uint? idImovel, Dictionary<uint, string?> nomes)
        {
            if (idImovel is not > 0)
                return null;

            if (nomes.TryGetValue(idImovel.Value, out var nome))
                return nome;

            nome = imovelService.Get(idImovel.Value)?.Nome;
            nomes[idImovel.Value] = nome;
            return nome;
        }

        private static string Nome(Dictionary<uint, Pessoa> pessoas, uint id)
        {
            if (id == 0 || !pessoas.TryGetValue(id, out var pessoa) || string.IsNullOrWhiteSpace(pessoa.Nome))
                return string.Empty;

            return pessoa.Nome;
        }
    }
}
