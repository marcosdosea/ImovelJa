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
    public class ImovelController : Controller
    {
        private readonly IImovelService imovelService;
        private readonly IAluguelService aluguelService;
        private readonly IPessoaLogada pessoaLogada;

        public ImovelController(IImovelService imovelService, IAluguelService aluguelService, IPessoaLogada pessoaLogada)
        {
            this.imovelService = imovelService;
            this.aluguelService = aluguelService;
            this.pessoaLogada = pessoaLogada;
        }

        // GET: ImovelController/Review
        [Authorize(Roles = "Administrador")]
        public ActionResult Review()
        {
            var imoveis = ImovelMapper.ToViewModel(imovelService.GetByValidacao("P")).ToList();
            PrepararMiniaturas(imoveis.Select(imovel => imovel.Id));
            return View(imoveis);
        }

        // GET: ImovelController/Validate/5
        [Authorize(Roles = "Administrador")]
        public ActionResult Validate(uint id)
        {
            var imovel = imovelService.Get(id);
            if (imovel != null)
                PrepararGaleria(id);
            var imovelViewModel = imovel != null ? ImovelMapper.ToViewModel(imovel) : new ImovelViewModel();
            return View(imovelViewModel);
        }

        // POST: ImovelController/Validate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public ActionResult Validate(ImovelViewModel imovelViewModel, bool aprovado)
        {
            try
            {
                imovelService.Approve(imovelViewModel.Id, aprovado);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);

                var imovel = imovelService.Get(imovelViewModel.Id);
                if (imovel != null)
                    PrepararGaleria(imovel.Id);
                var modelo = imovel != null ? ImovelMapper.ToViewModel(imovel) : imovelViewModel;
                return View(nameof(Validate), modelo);
            }

            return RedirectToAction(nameof(Review));
        }

        // GET: ImovelController/Search?Termo=casa&ValorMaximo=2000&Pagina=2
        [AllowAnonymous]
        public ActionResult Search(ImovelFiltroViewModel filtro)
        {
            ValidarIntervalos(filtro);
            ViewData["Filtro"] = filtro;

            if (!ModelState.IsValid)
            {
                ViewData["Total"] = 0;
                return View(Array.Empty<ImovelViewModel>());
            }

            var pagina = imovelService.GetByFiltro(ImovelMapper.ToDTO(filtro));
            filtro.Pagina = pagina.Pagina;
            filtro.TamanhoPagina = pagina.TamanhoPagina;
            ViewData["Total"] = pagina.Total;
            var modelos = ImovelMapper.ToViewModel(pagina.Itens).ToList();
            PrepararMiniaturas(modelos.Select(imovel => imovel.Id));
            return View(modelos);
        }

        // GET: Imovel
        public ActionResult Index()
        {
            var idPessoa = IdPessoaLogada();
            ViewData["IdPessoa"] = idPessoa;
            PrepararAlugueisDoInquilino(idPessoa);
            return View(ListarComMiniaturas(idPessoa));
        }

        // GET: Imovel/Create
        public ActionResult Create()
        {
            var idPessoa = IdPessoaLogada();
            ViewData["IdPessoa"] = idPessoa;
            return View(new ImovelViewModel { IdPessoaProprietario = idPessoa });
        }

        // POST: Imovel/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ImovelViewModel imovelViewModel, List<IFormFile>? fotos = null, List<IFormFile>? miniaturas = null)
        {
            // O proprietário é sempre a pessoa logada
            imovelViewModel.IdPessoaProprietario = IdPessoaLogada();
            ViewData["IdPessoa"] = imovelViewModel.IdPessoaProprietario;

            if (!ModelState.IsValid)
            {
                return View(imovelViewModel);
            }

            try
            {
                var imovel = ImovelMapper.ToEntity(imovelViewModel);
                imovel.FotoImovels = MontarFotosNovas(fotos, miniaturas);
                imovelService.Create(imovel);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(imovelViewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Imovel/Edit/5
        public ActionResult Edit(uint id)
        {
            var idPessoa = IdPessoaLogada();
            ViewData["IdPessoa"] = idPessoa;
            var imovel = imovelService.GetDoProprietario(id, idPessoa);
            var imovelViewModel = imovel != null
                ? ImovelMapper.ToViewModel(imovel)
                : new ImovelViewModel { IdPessoaProprietario = idPessoa };
            if (imovel != null)
                PrepararGaleria(id);
            return View(imovelViewModel);
        }

        // POST: Imovel/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            ImovelViewModel imovelViewModel,
            bool atualizarFotos = false,
            uint[]? fotosMantidas = null,
            List<IFormFile>? fotos = null,
            List<IFormFile>? miniaturas = null)
        {
            // O anúncio só é editado se pertencer à pessoa logada
            imovelViewModel.IdPessoaProprietario = IdPessoaLogada();
            ViewData["IdPessoa"] = imovelViewModel.IdPessoaProprietario;

            if (!ModelState.IsValid)
            {
                PrepararFotosDoFormulario(imovelViewModel.Id, atualizarFotos, fotosMantidas);
                return View(imovelViewModel);
            }

            if (imovelService.GetDoProprietario(imovelViewModel.Id, imovelViewModel.IdPessoaProprietario) == null)
            {
                ModelState.AddModelError(string.Empty, "Imóvel não encontrado.");
                PrepararFotosDoFormulario(imovelViewModel.Id, atualizarFotos, fotosMantidas);
                return View(imovelViewModel);
            }

            try
            {
                var entidade = ImovelMapper.ToEntity(imovelViewModel);
                if (atualizarFotos)
                    imovelService.Edit(entidade, MontarFotosEdicao(fotosMantidas, fotos, miniaturas));
                else
                    imovelService.Edit(entidade);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                PrepararFotosDoFormulario(imovelViewModel.Id, atualizarFotos, fotosMantidas);
                return View(imovelViewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Imovel/Delete/5
        public ActionResult Delete(uint id)
        {
            var idPessoa = IdPessoaLogada();
            ViewData["IdPessoa"] = idPessoa;
            var imovel = imovelService.GetDoProprietario(id, idPessoa);
            var imovelViewModel = imovel != null
                ? ImovelMapper.ToViewModel(imovel)
                : new ImovelViewModel { IdPessoaProprietario = idPessoa };
            return View(imovelViewModel);
        }

        // POST: Imovel/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(uint id)
        {
            var idPessoa = IdPessoaLogada();
            ViewData["IdPessoa"] = idPessoa;

            if (!ModelState.IsValid)
            {
                var invalido = imovelService.GetDoProprietario(id, idPessoa);
                var modeloInvalido = invalido != null
                    ? ImovelMapper.ToViewModel(invalido)
                    : new ImovelViewModel { Id = id, IdPessoaProprietario = idPessoa };
                return View(modeloInvalido);
            }

            var imovel = imovelService.GetDoProprietario(id, idPessoa);
            if (imovel == null)
            {
                ModelState.AddModelError(string.Empty, "Imóvel não encontrado.");
                return View(new ImovelViewModel { IdPessoaProprietario = idPessoa });
            }

            try
            {
                imovelService.Delete(id);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(ImovelMapper.ToViewModel(imovel));
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Imovel/Pause
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pause(uint id, bool pausado)
        {
            var idPessoa = IdPessoaLogada();
            ViewData["IdPessoa"] = idPessoa;
            PrepararAlugueisDoInquilino(idPessoa);

            if (!ModelState.IsValid)
            {
                return View(nameof(Index), ListarComMiniaturas(idPessoa));
            }

            if (imovelService.GetDoProprietario(id, idPessoa) == null)
            {
                ModelState.AddModelError(string.Empty, "Imóvel não encontrado.");
                return View(nameof(Index), ListarComMiniaturas(idPessoa));
            }

            try
            {
                imovelService.Pause(id, pausado);
            }
            catch (ServiceException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(nameof(Index), ListarComMiniaturas(idPessoa));
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: ImovelController/Details/5
        [AllowAnonymous]
        public ActionResult Details(uint id)
        {
            var idPessoa = pessoaLogada.GetIdPessoa();
            if (idPessoa != null)
            {
                var doDono = imovelService.GetDoProprietario(id, idPessoa.Value);
                if (doDono != null)
                {
                    ViewData["Dono"] = true;
                    ViewData["IdPessoa"] = idPessoa.Value;
                    ViewData["IdAluguel"] = aluguelService.GetByImovel(id)
                        .FirstOrDefault(aluguel => aluguel.Status == "A")?.Id;
                    PrepararGaleria(id);
                    return View(ImovelMapper.ToViewModel(doDono));
                }
            }

            var publico = imovelService.GetPublico(id);
            if (publico == null)
            {
                return NotFound();
            }

            PrepararGaleria(id);
            return View(ImovelMapper.ToViewModel(publico));
        }

        // GET: Imovel/Miniatura/5
        [AllowAnonymous]
        public ActionResult Miniatura(uint id)
        {
            if (!PodeVerFotos(id))
                return NotFound();

            var arquivo = imovelService.GetMiniatura(id);
            if (arquivo == null || arquivo.Length == 0)
                return NotFound();

            return File(arquivo, Methods.TipoDoArquivo(arquivo));
        }

        // GET: Imovel/Foto/5
        [AllowAnonymous]
        public ActionResult Foto(uint id, bool miniatura = false)
        {
            var foto = imovelService.GetFoto(id);
            if (foto != null && !PodeVerFotos(foto.IdImovel))
                return NotFound();

            var arquivo = foto == null
                ? null
                : miniatura && foto.ArquivoMiniatura is { Length: > 0 }
                    ? foto.ArquivoMiniatura
                    : foto.Arquivo;

            if (arquivo == null || arquivo.Length == 0)
                return NotFound();

            return File(arquivo, Methods.TipoDoArquivo(arquivo));
        }

        /// <summary>
        /// Id da pessoa logada, guardado na sessão; zero quando não houver pessoa, o que não encontra nenhum anúncio
        /// </summary>
        private uint IdPessoaLogada()
        {
            return pessoaLogada.GetIdPessoa() ?? 0;
        }

        private IEnumerable<ImovelViewModel> Listar(uint idPessoa)
        {
            var imoveis = imovelService.GetByProprietario(idPessoa).OrderBy(imovel => imovel.Id);
            return ImovelMapper.ToViewModel(imoveis);
        }

        private List<ImovelViewModel> ListarComMiniaturas(uint idPessoa)
        {
            var anuncios = Listar(idPessoa).ToList();
            var ids = anuncios.Select(imovel => imovel.Id).ToList();
            if (ViewBag.Alugueis is IEnumerable<AluguelViewModel> alugueis)
                ids.AddRange(alugueis.Select(aluguel => aluguel.IdImovel));
            PrepararMiniaturas(ids);
            return anuncios;
        }

        private void PrepararAlugueisDoInquilino(uint idPessoa)
        {
            ViewBag.Alugueis = aluguelService.GetByInquilino(idPessoa)
                .Where(aluguel => aluguel.Status == "A")
                .Select(aluguel => AluguelMapper.ToViewModel(aluguel, aluguel.IdImovelNavigation, null))
                .ToList();
        }

        private void PrepararMiniaturas(IEnumerable<uint> ids)
        {
            var comMiniatura = imovelService.GetImoveisComMiniatura(ids) ?? Enumerable.Empty<uint>();
            ViewData["ImoveisComMiniatura"] = comMiniatura.ToHashSet();
        }

        /// <summary>
        /// Fotos de anúncio aprovado e não pausado são públicas. Pendente, reprovado ou pausado só para o proprietário logado e o Administrador
        /// </summary>
        private bool PodeVerFotos(uint idImovel)
        {
            var imovel = imovelService.Get(idImovel);
            if (imovel == null)
                return false;

            if (imovel.StatusValidacao == "A" && imovel.Status != "P")
                return true;

            if (User?.IsInRole("Administrador") == true)
                return true;

            return imovel.IdPessoaProprietario == pessoaLogada.GetIdPessoa();
        }

        private void PrepararGaleria(uint idImovel)
        {
            ViewData["Fotos"] = (imovelService.GetIdsFotos(idImovel) ?? Enumerable.Empty<uint>()).ToList();
            var comMiniatura = imovelService.GetImoveisComMiniatura(new[] { idImovel });
            ViewData["TemMiniatura"] = comMiniatura != null && comMiniatura.Any();
        }

        /// <summary>
        /// No retorno com erro, mantém só as fotos que o formulário ainda enviou.
        /// Sem o formulário de fotos, recarrega as que estão gravadas, para um Edit antigo não apagar nada
        /// </summary>
        private void PrepararFotosDoFormulario(uint idImovel, bool atualizarFotos, uint[]? fotosMantidas)
        {
            if (!atualizarFotos)
            {
                PrepararGaleria(idImovel);
                return;
            }

            ViewData["Fotos"] = fotosMantidas?.Where(id => id != 0).ToList() ?? new List<uint>();
        }

        private static List<FotoImovel> MontarFotosEdicao(uint[]? fotosMantidas, List<IFormFile>? fotos, List<IFormFile>? miniaturas)
        {
            var lista = new List<FotoImovel>();
            if (fotosMantidas != null)
            {
                foreach (var id in fotosMantidas)
                {
                    if (id != 0)
                        lista.Add(new FotoImovel { Id = id });
                }
            }

            lista.AddRange(MontarFotosNovas(fotos, miniaturas));
            return lista;
        }

        private static List<FotoImovel> MontarFotosNovas(List<IFormFile>? fotos, List<IFormFile>? miniaturas)
        {
            var lista = new List<FotoImovel>();
            if (fotos == null)
                return lista;

            for (var i = 0; i < fotos.Count; i++)
            {
                var arquivo = fotos[i];
                if (arquivo == null || arquivo.Length == 0)
                    continue;

                byte[]? miniatura = null;
                if (miniaturas != null && i < miniaturas.Count && miniaturas[i] != null && miniaturas[i].Length > 0)
                    miniatura = Methods.LerArquivo(miniaturas[i]);

                lista.Add(new FotoImovel
                {
                    Arquivo = Methods.LerArquivo(arquivo),
                    ArquivoMiniatura = miniatura
                });
            }

            return lista;
        }

        private void ValidarIntervalos(ImovelFiltroViewModel filtro)
        {
            if (filtro.ValorMinimo > filtro.ValorMaximo)
            {
                ModelState.AddModelError(
                    nameof(filtro.ValorMaximo),
                    "O valor máximo deve ser maior ou igual ao valor mínimo");
            }

            if (filtro.AreaMinima > filtro.AreaMaxima)
            {
                ModelState.AddModelError(
                    nameof(filtro.AreaMaxima),
                    "A área máxima deve ser maior ou igual à área mínima");
            }
        }
    }
}