using Core;
using Core.Service;
using ImovelJaWeb.Helpers;
using ImovelJaWeb.Mappers;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaWeb.Controllers
{
    [Authorize]
    public class AssinaturaController : Controller
    {
        private readonly IAssinaturaService assinaturaService;
        private readonly IPlanoService planoService;
        private readonly IPessoaLogada pessoaLogada;

        public AssinaturaController(IAssinaturaService assinaturaService, IPlanoService planoService, IPessoaLogada pessoaLogada)
        {
            this.assinaturaService = assinaturaService;
            this.planoService = planoService;
            this.pessoaLogada = pessoaLogada;
        }

        // GET: Assinatura
        public ActionResult Index()
        {
            var idPessoa = IdPessoaLogada();
            var assinatura = assinaturaService.GetByPessoa(idPessoa);
            var assinaturaViewModel = assinatura != null
                ? AssinaturaMapper.ToViewModel(assinatura)
                : new AssinaturaViewModel { IdPessoa = idPessoa };

            PrepararPlanoAtual(assinaturaViewModel.IdPlano);
            return View(assinaturaViewModel);
        }

        // GET: Assinatura/Create
        public ActionResult Create()
        {
            PrepararPlanosDisponiveis();
            return View(new AssinaturaViewModel { IdPessoa = IdPessoaLogada() });
        }

        // POST: Assinatura/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(AssinaturaViewModel assinaturaViewModel)
        {
            // A assinatura é sempre da pessoa logada
            assinaturaViewModel.IdPessoa = IdPessoaLogada();
            ModelState.Remove(nameof(AssinaturaViewModel.IdPessoa));

            if (!ModelState.IsValid)
            {
                PrepararPlanosDisponiveis();
                return View(assinaturaViewModel);
            }

            try
            {
                assinaturaService.Create(AssinaturaMapper.ToEntity(assinaturaViewModel));
                InformarPlanoAtivado(assinaturaViewModel.IdPlano);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                PrepararPlanosDisponiveis();
                return View(assinaturaViewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Assinatura/Edit/5
        public ActionResult Edit(uint id)
        {
            var assinatura = AssinaturaDaPessoaLogada(id);
            var assinaturaViewModel = assinatura != null ? AssinaturaMapper.ToViewModel(assinatura) : new AssinaturaViewModel();

            PrepararPlanosDisponiveis();
            return View(assinaturaViewModel);
        }

        // POST: Assinatura/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AssinaturaViewModel assinaturaViewModel)
        {
            if (AssinaturaDaPessoaLogada(assinaturaViewModel.Id) == null)
            {
                PrepararPlanosDisponiveis();
                return View(new AssinaturaViewModel());
            }

            assinaturaViewModel.IdPessoa = IdPessoaLogada();
            ModelState.Remove(nameof(AssinaturaViewModel.IdPessoa));

            if (!ModelState.IsValid)
            {
                PrepararPlanosDisponiveis();
                return View(assinaturaViewModel);
            }

            try
            {
                assinaturaService.Edit(AssinaturaMapper.ToEntity(assinaturaViewModel));
                InformarPlanoAtivado(assinaturaViewModel.IdPlano);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                PrepararPlanosDisponiveis();
                return View(assinaturaViewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Assinatura/Cancel/5
        public ActionResult Cancel(uint id)
        {
            var assinatura = AssinaturaDaPessoaLogada(id);
            var assinaturaViewModel = assinatura != null ? AssinaturaMapper.ToViewModel(assinatura) : new AssinaturaViewModel();

            PrepararPlanoAtual(assinaturaViewModel.IdPlano);
            return View(assinaturaViewModel);
        }

        // POST: Assinatura/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(AssinaturaViewModel assinaturaViewModel)
        {
            if (AssinaturaDaPessoaLogada(assinaturaViewModel.Id) == null)
            {
                PrepararPlanoAtual(0);
                return View(new AssinaturaViewModel());
            }

            try
            {
                assinaturaService.Cancel(assinaturaViewModel.Id);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);

                var assinatura = assinaturaService.Get(assinaturaViewModel.Id);
                var modelo = assinatura != null ? AssinaturaMapper.ToViewModel(assinatura) : assinaturaViewModel;

                PrepararPlanoAtual(modelo.IdPlano);
                return View(modelo);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Id da pessoa logada, guardado na sessão; zero quando não houver pessoa
        /// </summary>
        private uint IdPessoaLogada()
        {
            return pessoaLogada.GetIdPessoa() ?? 0;
        }

        /// <summary>
        /// Busca a assinatura somente se ela pertencer à pessoa logada
        /// </summary>
        /// <param name="id">id da assinatura</param>
        /// <returns>dados da assinatura ou nulo se não existir ou for de outra pessoa</returns>
        private Assinatura? AssinaturaDaPessoaLogada(uint id)
        {
            var assinatura = assinaturaService.Get(id);
            return assinatura != null && assinatura.IdPessoa == IdPessoaLogada() ? assinatura : null;
        }

        /// <summary>
        /// Guarda o nome do plano contratado para a tela de meu plano exibir a confirmação de plano ativado (Tela_005.1.1)
        /// </summary>
        /// <param name="idPlano">id do plano contratado</param>
        private void InformarPlanoAtivado(uint idPlano)
        {
            TempData["PlanoAtivado"] = planoService.Get(idPlano)?.Nome;
        }

        private void PrepararPlanoAtual(uint idPlano)
        {
            var plano = idPlano != 0 ? planoService.Get(idPlano) : null;
            ViewBag.PlanoAtual = plano != null ? PlanoMapper.ToViewModel(plano) : null;
        }

        private void PrepararPlanosDisponiveis()
        {
            var planos = planoService.GetAll()
                .Where(plano => plano.Status == "A")
                .OrderBy(plano => plano.Valor);

            ViewBag.PlanosDisponiveis = PlanoMapper.ToViewModel(planos);
        }
    }
}
