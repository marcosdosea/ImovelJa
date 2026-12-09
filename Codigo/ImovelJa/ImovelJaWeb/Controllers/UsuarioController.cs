using Core.Service;
using ImovelJaWeb.Areas.Identity.Data;
using ImovelJaWeb.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaWeb.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class UsuarioController : Controller
    {
        private readonly IPessoaService pessoaService;
        private readonly IImovelService imovelService;
        private readonly UserManager<UsuarioIdentity> userManager;

        public UsuarioController(IPessoaService pessoaService, IImovelService imovelService, UserManager<UsuarioIdentity> userManager)
        {
            this.pessoaService = pessoaService;
            this.imovelService = imovelService;
            this.userManager = userManager;
        }
        // GET: PessoaController/Index
        public ActionResult Index()
        {
            var pessoas = pessoaService.GetUsuarios();
            var pessoasViewModel = PessoaMapper.ToViewModel(pessoas);
            return View(pessoasViewModel);
        }

        // GET: PessoaController/Details/5
        public ActionResult Details(uint id)
        {
            var pessoa = pessoaService.Get(id);
            if(pessoa == null)
            {
                return NotFound();
            }
            ViewBag.imoveis = imovelService.GetByProprietario(id)
                .Select(ImovelMapper.ToViewModel)
                .ToList();
            
            return View(PessoaMapper.ToViewModel(pessoa));
        }

        // POST: UsuarioController/Activate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Activate(uint id, bool ativo)
        {
            try
            {
                pessoaService.Activate(id, ativo);
                if (!ativo)
                    await EncerrarLogin(id);

                TempData["Mensagem"] = ativo ? "Usuário ativado com sucesso." : "Usuário bloqueado com sucesso.";
            }
            catch (ServiceException ex)
            {
                TempData["Erro"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Troca o carimbo de segurança da conta para que quem foi bloqueado saia na próxima validação do login
        /// </summary>
        private async Task EncerrarLogin(uint idPessoa)
        {
            var email = pessoaService.Get(idPessoa)?.Email;
            if (string.IsNullOrEmpty(email))
                return;

            var usuario = await userManager.FindByEmailAsync(email);
            if (usuario != null)
                await userManager.UpdateSecurityStampAsync(usuario);
        }
    }
}
