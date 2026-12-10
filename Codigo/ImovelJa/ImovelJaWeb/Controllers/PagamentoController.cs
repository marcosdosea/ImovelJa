using System.ComponentModel.DataAnnotations;
using Core;
using Core.Service;
using ImovelJaWeb.Helpers;
using ImovelJaWeb.Mappers;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Util;

namespace ImovelJaWeb.Controllers
{
    [Authorize]
    public class PagamentoController : Controller
    {
        private static readonly ArquivoPermitidoAttribute ValidacaoComprovante = new(
            TipoArquivo.Pdf | TipoArquivo.Jpg | TipoArquivo.Png,
            5 * 1024 * 1024)
        {
            NomeArquivo = "comprovante"
        };

        private readonly IPagamentoService pagamentoService;
        private readonly IAluguelService aluguelService;
        private readonly IImovelService imovelService;
        private readonly IPessoaLogada pessoaLogada;

        public PagamentoController(IPagamentoService pagamentoService, IAluguelService aluguelService, IImovelService imovelService, IPessoaLogada pessoaLogada)
        {
            this.pagamentoService = pagamentoService;
            this.aluguelService = aluguelService;
            this.imovelService = imovelService;
            this.pessoaLogada = pessoaLogada;
        }

        // GET: Pagamento/Details/5
        public ActionResult Details(uint id)
        {
            var idPessoa = IdPessoaLogada();
            ViewData[AluguelController.ChaveIdPessoa] = idPessoa;

            try
            {
                var pagamento = pagamentoService.Get(id);
                if (pagamento == null || !PodeAcessar(pagamento, idPessoa))
                    return NotFound();

                ViewData["Dono"] = !DoInquilino(pagamento, idPessoa);
                return View(MontarModelo(pagamento));
            }
            catch (ServiceException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(new PagamentoViewModel { Id = id });
            }
        }

        // GET: Pagamento/Create?idAluguel=4&mes=2026-12-01
        public ActionResult Create(uint idAluguel, DateTime mes)
        {
            var idPessoa = IdPessoaLogada();
            ViewData[AluguelController.ChaveIdPessoa] = idPessoa;

            var aluguel = aluguelService.GetDoProprietario(idAluguel, idPessoa);
            if (aluguel == null)
                return NotFound();

            var referencia = mes == default ? DateTime.Today : mes;
            var mesReferencia = new DateTime(referencia.Year, referencia.Month, 1);

            var registrado = pagamentoService.GetByAluguel(idAluguel)
                .FirstOrDefault(pagamento => pagamento.MesReferencia.Year == mesReferencia.Year
                                          && pagamento.MesReferencia.Month == mesReferencia.Month);
            if (registrado != null)
                return RedirectToAction(nameof(Edit), new { id = registrado.Id });

            return View(new PagamentoViewModel
            {
                IdAluguel = idAluguel,
                MesReferencia = mesReferencia,
                ValorAluguel = aluguel.Valor,
                NomeImovel = NomeDoImovel(aluguel)
            });
        }

        // POST: Pagamento/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(PagamentoViewModel pagamentoViewModel, IFormFile? comprovante, bool pago)
        {
            var idPessoa = IdPessoaLogada();
            ViewData[AluguelController.ChaveIdPessoa] = idPessoa;

            pagamentoViewModel.Id = 0;
            pagamentoViewModel.Status = pago ? "PA" : "PE";

            ValidarComprovante(comprovante);

            if (!ModelState.IsValid)
                return View(pagamentoViewModel);

            try
            {
                if (aluguelService.GetDoProprietario(pagamentoViewModel.IdAluguel, idPessoa) == null)
                    return NotFound();

                if (comprovante != null && comprovante.Length > 0)
                    pagamentoViewModel.Comprovante = Methods.LerArquivo(comprovante);

                pagamentoService.Create(PagamentoMapper.ToEntity(pagamentoViewModel));
            }
            catch (ServiceException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(pagamentoViewModel);
            }

            return RedirectToAction(nameof(AluguelController.Details), "Aluguel", new { id = pagamentoViewModel.IdAluguel });
        }

        // GET: Pagamento/Edit/5
        public ActionResult Edit(uint id)
        {
            var idPessoa = IdPessoaLogada();
            ViewData[AluguelController.ChaveIdPessoa] = idPessoa;

            try
            {
                var pagamento = pagamentoService.Get(id);
                if (pagamento == null || !PodeAcessar(pagamento, idPessoa))
                    return NotFound();

                return View(MontarModelo(pagamento));
            }
            catch (ServiceException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(new PagamentoViewModel { Id = id });
            }
        }

        // POST: Pagamento/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(PagamentoViewModel pagamentoViewModel, IFormFile? comprovante, bool pago)
        {
            var idPessoa = IdPessoaLogada();
            ViewData[AluguelController.ChaveIdPessoa] = idPessoa;

            if (pago)
                pagamentoViewModel.Status = "PA";
            else if (pagamentoViewModel.Status == "PA")
                pagamentoViewModel.Status = "PE";

            ValidarComprovante(comprovante);

            if (!ModelState.IsValid)
                return View(pagamentoViewModel);

            try
            {
                var atual = pagamentoService.Get(pagamentoViewModel.Id);
                if (atual == null || !PodeAcessar(atual, idPessoa))
                    return NotFound();

                pagamentoViewModel.IdAluguel = atual.IdAluguel;
                pagamentoViewModel.MesReferencia = atual.MesReferencia;

                if (comprovante != null && comprovante.Length > 0)
                    pagamentoViewModel.Comprovante = Methods.LerArquivo(comprovante);

                pagamentoService.Edit(PagamentoMapper.ToEntity(pagamentoViewModel));
            }
            catch (ServiceException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(pagamentoViewModel);
            }

            return RedirectToAction(nameof(AluguelController.Details), "Aluguel", new { id = pagamentoViewModel.IdAluguel });
        }

        // GET: Pagamento/Comprovante/5
        public ActionResult Comprovante(uint id)
        {
            var idPessoa = IdPessoaLogada();
            try
            {
                var pagamento = pagamentoService.Get(id);
                if (pagamento == null || !PodeAcessar(pagamento, idPessoa)
                    || pagamento.Comprovante == null || pagamento.Comprovante.Length == 0)
                    return NotFound();

                return File(pagamento.Comprovante, Methods.TipoDoArquivo(pagamento.Comprovante));
            }
            catch (ServiceException)
            {
                return NotFound();
            }
        }

        /// <summary>
        /// Id da pessoa logada, guardado na sessão; zero quando não houver pessoa
        /// </summary>
        private uint IdPessoaLogada()
        {
            return pessoaLogada.GetIdPessoa() ?? 0;
        }

        private PagamentoViewModel MontarModelo(Pagamento pagamento)
        {
            var modelo = PagamentoMapper.ToViewModel(pagamento);
            modelo.NomeImovel = NomeDoImovel(pagamento.IdAluguelNavigation);
            return modelo;
        }

        private string NomeDoImovel(Aluguel? aluguel)
        {
            if (aluguel == null)
                return string.Empty;

            var imovel = aluguel.IdImovelNavigation != null && aluguel.IdImovelNavigation.Id != 0
                ? aluguel.IdImovelNavigation
                : aluguel.IdImovel == 0 ? null : imovelService.Get(aluguel.IdImovel);

            if (imovel == null || string.IsNullOrWhiteSpace(imovel.Nome))
                return string.Empty;

            if (string.IsNullOrWhiteSpace(imovel.Cidade)
                || imovel.Nome.Contains(imovel.Cidade, StringComparison.CurrentCultureIgnoreCase))
                return imovel.Nome;

            return $"{imovel.Nome} — {imovel.Cidade}";
        }

        /// <summary>
        /// Confere se a pessoa pode ver ou alterar o pagamento: o inquilino do aluguel ou o dono do imóvel alugado
        /// </summary>
        /// <param name="pagamento">pagamento com o aluguel carregado</param>
        /// <param name="idPessoa">id da pessoa</param>
        /// <returns>verdadeiro se a pessoa for o inquilino ou o dono</returns>
        private bool PodeAcessar(Pagamento pagamento, uint idPessoa)
        {
            return DoInquilino(pagamento, idPessoa)
                || aluguelService.GetDoProprietario(pagamento.IdAluguel, idPessoa) != null;
        }

        private static bool DoInquilino(Pagamento pagamento, uint idPessoa)
        {
            return pagamento.IdAluguelNavigation != null
                && pagamento.IdAluguelNavigation.IdPessoaInquilino == idPessoa;
        }

        private void ValidarComprovante(IFormFile? comprovante)
        {
            if (comprovante == null)
                return;

            var resultado = ValidacaoComprovante.GetValidationResult(
                comprovante,
                new ValidationContext(comprovante) { MemberName = nameof(comprovante) });

            if (resultado != ValidationResult.Success && !string.IsNullOrWhiteSpace(resultado?.ErrorMessage))
                ModelState.AddModelError(nameof(comprovante), resultado.ErrorMessage);
        }
    }
}
