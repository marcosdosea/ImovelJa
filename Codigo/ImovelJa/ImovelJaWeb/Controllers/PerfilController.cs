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
    public class PerfilController : Controller
    {
        private readonly IPessoaService pessoaService;
        private readonly IAssinaturaService assinaturaService;
        private readonly IPlanoService planoService;
        private readonly IPessoaLogada pessoaLogada;

        public PerfilController(IPessoaService pessoaService, IAssinaturaService assinaturaService, IPlanoService planoService, IPessoaLogada pessoaLogada)
        {
            this.pessoaService = pessoaService;
            this.assinaturaService = assinaturaService;
            this.planoService = planoService;
            this.pessoaLogada = pessoaLogada;
        }

        // GET: Perfil
        public ActionResult Index()
        {
            var pessoa = PessoaLogada();
            if (pessoa == null)
                return NotFound();

            PrepararPlano(pessoa.Id);
            return View(Montar(pessoa));
        }

        // POST: Perfil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(PerfilViewModel perfil)
        {
            var pessoa = PessoaLogada();
            if (pessoa == null)
                return NotFound();

            if (pessoa.Tipo == "F" && perfil.DataNascimento == null)
                ModelState.AddModelError(nameof(perfil.DataNascimento), "A data de nascimento é obrigatória.");
            else if (perfil.DataNascimento > DateTime.Today)
                ModelState.AddModelError(nameof(perfil.DataNascimento), "A data de nascimento não pode ser futura.");

            if (ModelState.IsValid)
            {
                pessoa.Nome = perfil.Nome.Trim();
                pessoa.Telefone = string.IsNullOrWhiteSpace(perfil.Telefone) ? null : Methods.RemoveNaoNumericos(perfil.Telefone);
                if (pessoa.Tipo == "F")
                    pessoa.DataNascimento = perfil.DataNascimento;

                try
                {
                    pessoaService.Edit(pessoa);
                    TempData["Mensagem"] = "Dados atualizados com sucesso.";
                    return RedirectToAction(nameof(Index));
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            // Os campos só para leitura vêm sempre do cadastro, e não do formulário
            var dados = Montar(pessoa);
            perfil.Tipo = dados.Tipo;
            perfil.Email = dados.Email;
            perfil.Documento = dados.Documento;
            PrepararPlano(pessoa.Id);
            return View(perfil);
        }

        private Pessoa? PessoaLogada()
        {
            var idPessoa = pessoaLogada.GetIdPessoa();
            return idPessoa == null ? null : pessoaService.Get(idPessoa.Value);
        }

        private static PerfilViewModel Montar(Pessoa pessoa)
        {
            var documento = pessoa.Tipo == "J" ? pessoa.Cnpj : pessoa.Cpf;
            if (pessoa.Tipo == "J" && documento is { Length: 14 })
                documento = Methods.PatternCnpj(documento);
            else if (documento is { Length: 11 })
                documento = Methods.PatternCpf(documento);

            return new PerfilViewModel
            {
                Nome = pessoa.Nome,
                DataNascimento = pessoa.DataNascimento,
                Telefone = pessoa.Telefone,
                Tipo = pessoa.Tipo,
                Email = pessoa.Email,
                Documento = documento
            };
        }

        /// <summary>
        /// Prepara o bloco Meu Plano, com a assinatura da pessoa e o plano em vigor
        /// </summary>
        private void PrepararPlano(uint idPessoa)
        {
            var assinatura = assinaturaService.GetByPessoa(idPessoa);
            var modelo = assinatura != null
                ? AssinaturaMapper.ToViewModel(assinatura)
                : new AssinaturaViewModel { IdPessoa = idPessoa };

            var plano = modelo.IdPlano != 0 ? planoService.Get(modelo.IdPlano) : null;
            ViewBag.PlanoAtual = plano != null ? PlanoMapper.ToViewModel(plano) : null;
            ViewData["Assinatura"] = modelo;
        }
    }
}
