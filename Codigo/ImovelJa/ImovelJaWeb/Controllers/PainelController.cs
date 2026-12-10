using Core.Service;
using ImovelJaWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaWeb.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class PainelController : Controller
    {
        private readonly IPessoaService pessoaService;
        private readonly IImovelService imovelService;
        private readonly IPlanoService planoService;

        public PainelController(IPessoaService pessoaService, IImovelService imovelService, IPlanoService planoService)
        {
            this.pessoaService = pessoaService;
            this.imovelService = imovelService;
            this.planoService = planoService;
        }

        // GET: Painel
        public ActionResult Index()
        {
            return View(new PainelViewModel
            {
                Usuarios = pessoaService.GetUsuarios().Count(),
                AnunciosPendentes = imovelService.GetByValidacao("P").Count(),
                PlanosAtivos = planoService.GetAll().Count(plano => plano.Status == "A")
            });
        }
    }
}
