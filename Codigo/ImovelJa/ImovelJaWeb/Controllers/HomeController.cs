using Core.DTO;
using Core.Service;
using ImovelJaWeb.Mappers;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace ImovelJaWeb.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        public const int QuantidadeRecentes = 4;

        private readonly IImovelService imovelService;

        public HomeController(IImovelService imovelService)
        {
            this.imovelService = imovelService;
        }

        // GET: Home
        public IActionResult Index()
        {
            // A busca já devolve os anúncios públicos do mais recente para o mais antigo
            var pagina = imovelService.GetByFiltro(new ImovelFiltroDTO { Pagina = 1, TamanhoPagina = QuantidadeRecentes });
            var recentes = ImovelMapper.ToViewModel(pagina.Itens).ToList();

            var comMiniatura = imovelService.GetImoveisComMiniatura(recentes.Select(imovel => imovel.Id)) ?? Enumerable.Empty<uint>();
            ViewData["ImoveisComMiniatura"] = comMiniatura.ToHashSet();
            return View(recentes);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
