// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Core;
using Core.Service;
using ImovelJaWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Util;

namespace ImovelJaWeb.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<UsuarioIdentity> _signInManager;
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly IUserStore<UsuarioIdentity> _userStore;
        private readonly IUserEmailStore<UsuarioIdentity> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly IPessoaService _pessoaService;

        public RegisterModel(
            UserManager<UsuarioIdentity> userManager,
            IUserStore<UsuarioIdentity> userStore,
            SignInManager<UsuarioIdentity> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            IPessoaService pessoaService)
        {
            _pessoaService = pessoaService;
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel : IValidatableObject
        {
            /// <summary>
            /// F para pessoa física ou J para pessoa jurídica
            /// </summary>
            [Required(ErrorMessage = "Escolha o tipo de pessoa.")]
            [RegularExpression("^(F|J)$", ErrorMessage = "Escolha o tipo de pessoa.")]
            [Display(Name = "Tipo de pessoa")]
            public string Tipo { get; set; } = "F";

            [Display(Name = "CPF")]
            public string Cpf { get; set; }

            [Display(Name = "CNPJ")]
            public string Cnpj { get; set; }

            [Required(ErrorMessage = "O nome é obrigatório.")]
            [StringLength(150, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
            [Display(Name = "Nome completo")]
            public string Nome { get; set; }

            [DataType(DataType.Date)]
            [Display(Name = "Data de nascimento")]
            public DateTime? DataNascimento { get; set; }

            [RegularExpression(@"^\(?\d{2}\)?\s?\d{4,5}-?\d{4}$", ErrorMessage = "Informe o telefone com DDD, por exemplo (79) 99999-9999.")]
            [Display(Name = "Telefone")]
            public string Telefone { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required(ErrorMessage = "O e-mail é obrigatório.")]
            [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
            [Display(Name = "E-mail")]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required(ErrorMessage = "A senha é obrigatória.")]
            [StringLength(100, ErrorMessage = "A senha deve ter entre {2} e {1} caracteres.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Senha")]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [DataType(DataType.Password)]
            [Display(Name = "Confirmar senha")]
            [Compare("Password", ErrorMessage = "A senha e a confirmação não são iguais.")]
            public string ConfirmPassword { get; set; }

            /// <summary>
            /// Valida só os campos do tipo de pessoa escolhido: CPF e data de nascimento
            /// para pessoa física, CNPJ (numérico ou alfanumérico) para pessoa jurídica
            /// </summary>
            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (Tipo == "F")
                {
                    if (string.IsNullOrWhiteSpace(Cpf))
                        yield return new ValidationResult("O CPF é obrigatório.", [nameof(Cpf)]);
                    else if (!Methods.ValidarCpf(Methods.RemoveNaoNumericos(Cpf)))
                        yield return new ValidationResult("CPF inválido.", [nameof(Cpf)]);

                    if (DataNascimento == null)
                        yield return new ValidationResult("A data de nascimento é obrigatória.", [nameof(DataNascimento)]);
                    else if (DataNascimento > DateTime.Today)
                        yield return new ValidationResult("A data de nascimento não pode ser futura.", [nameof(DataNascimento)]);
                }
                else if (Tipo == "J")
                {
                    if (string.IsNullOrWhiteSpace(Cnpj))
                        yield return new ValidationResult("O CNPJ é obrigatório.", [nameof(Cnpj)]);
                    else if (!Methods.ValidarCnpj(Cnpj))
                        yield return new ValidationResult("CNPJ inválido.", [nameof(Cnpj)]);
                }
            }

            /// <summary>
            /// Monta a pessoa do sistema com os dados do cadastro, guardando documento e telefone sem pontuação
            /// </summary>
            public Pessoa ParaPessoa()
            {
                var fisica = Tipo == "F";
                return new Pessoa
                {
                    Tipo = Tipo,
                    Nome = Nome.Trim(),
                    Email = Email,
                    Telefone = string.IsNullOrWhiteSpace(Telefone) ? null : Methods.RemoveNaoNumericos(Telefone),
                    Cpf = fisica ? Methods.RemoveNaoNumericos(Cpf) : null,
                    Cnpj = fisica ? null : Methods.NormalizarCnpj(Cnpj),
                    DataNascimento = fisica ? DataNascimento : null
                };
            }
        }


        public async Task OnGetAsync(string returnUrl = null)
        {
            // Começa com Pessoa Física marcada, como no protótipo
            Input = new InputModel();
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            if (ModelState.IsValid)
            {
                // Confere os dados da pessoa antes de criar o login, para não criar usuário sem pessoa
                var pessoa = Input.ParaPessoa();
                try
                {
                    _pessoaService.VerificarCadastro(pessoa);
                }
                catch (ServiceException excecao)
                {
                    ModelState.AddModelError(string.Empty, excecao.Message);
                    return Page();
                }

                var user = CreateUser();

                await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);
                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    // Se a pessoa não for gravada por qualquer erro, o login é desfeito
                    // para não sobrar usuário sem pessoa
                    try
                    {
                        _pessoaService.Create(pessoa);
                    }
                    catch (Exception excecao)
                    {
                        _logger.LogError(excecao, "Erro ao gravar a pessoa do cadastro.");
                        await _userManager.DeleteAsync(user);
                        ModelState.AddModelError(string.Empty, excecao is ServiceException
                            ? excecao.Message
                            : "Não foi possível criar a conta. Tente novamente.");
                        return Page();
                    }

                    _logger.LogInformation("User created a new account with password.");

                    var userId = await _userManager.GetUserIdAsync(user);
                    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                    var callbackUrl = Url.Page(
                        "/Account/ConfirmEmail",
                        pageHandler: null,
                        values: new { area = "Identity", userId = userId, code = code, returnUrl = returnUrl },
                        protocol: Request.Scheme);

                    await _emailSender.SendEmailAsync(Input.Email, "Confirme seu e-mail",
                        $"Para ativar sua conta no ImóvelJá, <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clique aqui</a>.");

                    if (_userManager.Options.SignIn.RequireConfirmedAccount)
                    {
                        return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl = returnUrl });
                    }
                    else
                    {
                        HttpContext.Session.Clear();
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return LocalRedirect(returnUrl);
                    }
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }

        private UsuarioIdentity CreateUser()
        {
            try
            {
                return Activator.CreateInstance<UsuarioIdentity>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(UsuarioIdentity)}'. " +
                    $"Ensure that '{nameof(UsuarioIdentity)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<UsuarioIdentity> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<UsuarioIdentity>)_userStore;
        }
    }
}
