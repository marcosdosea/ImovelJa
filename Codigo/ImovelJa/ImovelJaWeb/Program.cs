using Core;
using Core.Service;
using ImovelJaWeb.Filter;
using ImovelJaWeb.Helpers;
using Microsoft.EntityFrameworkCore;
using Service;
using ImovelJaWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ImovelJaWeb
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews(options =>
            {
                options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
                    nome => $"O campo {nome} deve ser um número.");
                options.Filters.Add<CustomExceptionFilter>();
            });

            builder.Services.AddDbContext<ImovelJaContext>(options =>
                options.UseMySQL(builder.Configuration.GetConnectionString("ImovelJaDatabase") ?? throw new InvalidOperationException("Conexão com o banco de dados não foi possível. Favor entrar em contato com o Administrador.")));

            builder.Services.AddDbContext<IdentityContext>(options =>
                options.UseMySQL(builder.Configuration.GetConnectionString("IdentityDatabase") ?? throw new InvalidOperationException("Conexão com o banco de dados não foi possível. Favor entrar em contato com o Administrador.")));

            builder.Services.AddDefaultIdentity<UsuarioIdentity>(
                options =>
                {
                    // SignIn settings
                    options.SignIn.RequireConfirmedAccount = true;
                    options.SignIn.RequireConfirmedEmail = true;
                    options.SignIn.RequireConfirmedPhoneNumber = false;

                    // Password settings
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequiredLength = 8;

                    // Default User settings.
                    options.User.AllowedUserNameCharacters =
                            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                    options.User.RequireUniqueEmail = true;

                    // Default Lockout settings
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.AllowedForNewUsers = true;
                }).AddRoles<IdentityRole>()
                .AddErrorDescriber<IdentityErrosPortugues>()
                .AddEntityFrameworkStores<IdentityContext>();

            // As páginas de gerenciamento de conta do Identity ficam desativadas: os dados da pessoa
            // são mantidos pelo sistema, e a senha é trocada pela recuperação de senha
            builder.Services.AddRazorPages(options =>
                options.Conventions.AddAreaFolderRouteModelConvention("Identity", "/Account/Manage",
                    pagina => pagina.Selectors.Clear()));

            //Configure tokens life
            builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
                //sets a 2 hour lifetime of the generated token to reset password/email/phone number
                options.TokenLifespan = TimeSpan.FromHours(2)
            );

            // Quem é bloqueado pelo administrador perde o login na próxima validação do cookie
            builder.Services.Configure<SecurityStampValidatorOptions>(options =>
                options.ValidationInterval = TimeSpan.FromMinutes(1)
            );

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "ImovelJa";
                options.Cookie.HttpOnly = true;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
                options.ReturnUrlParameter = CookieAuthenticationDefaults.ReturnUrlParameter;
                options.SlidingExpiration = true;
            });

            builder.Services.AddTransient<IEmailSender, EmailSender>();

            // Sessão: guarda só o id da pessoa logada, com o mesmo tempo do cookie de login
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(60);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IPessoaLogada, PessoaLogada>();

            builder.Services.AddTransient<IImovelService, ImovelService>();
            builder.Services.AddTransient<IPessoaService, PessoaService>();
            builder.Services.AddTransient<IMensagemService, MensagemService>();
            builder.Services.AddTransient<IPlanoService, PlanoService>();
            builder.Services.AddTransient<IAssinaturaService, AssinaturaService>();
            builder.Services.AddTransient<ICobrancaService, CobrancaSimuladaService>();
            builder.Services.AddTransient<IAluguelService, AluguelService>();
            builder.Services.AddTransient<IPagamentoService, PagamentoService>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSession();

            app.MapRazorPages();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
