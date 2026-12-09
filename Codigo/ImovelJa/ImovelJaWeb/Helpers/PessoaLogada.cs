using Core.Service;

namespace ImovelJaWeb.Helpers
{
    /// <summary>
    /// Ponto único para obter o id da pessoa logada, guardado na sessão
    /// </summary>
    public class PessoaLogada : IPessoaLogada
    {
        public const string SessionKeyIdPessoa = "IdPessoa";

        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly IPessoaService pessoaService;

        public PessoaLogada(IHttpContextAccessor httpContextAccessor, IPessoaService pessoaService)
        {
            this.httpContextAccessor = httpContextAccessor;
            this.pessoaService = pessoaService;
        }

        /// <summary>
        /// Devolve o id da pessoa logada. Se ainda não estiver na sessão, busca a pessoa pelo e-mail do login e grava o id
        /// </summary>
        /// <returns>id da pessoa ou nulo se não houver login, pessoa ou se ela estiver bloqueada</returns>
        public uint? GetIdPessoa()
        {
            var httpContext = httpContextAccessor.HttpContext;
            var email = httpContext?.User.Identity?.Name;
            if (httpContext == null || string.IsNullOrEmpty(email))
                return null;

            var idPessoa = httpContext.Session.GetInt32(SessionKeyIdPessoa);
            if (idPessoa != null)
                return (uint)idPessoa.Value;

            var pessoa = pessoaService.GetByEmail(email);
            if (pessoa == null || pessoa.Status == "B")
                return null;

            httpContext.Session.SetInt32(SessionKeyIdPessoa, (int)pessoa.Id);
            return pessoa.Id;
        }

        /// <summary>
        /// Devolve o primeiro nome da pessoa logada, para o cumprimento do menu
        /// </summary>
        /// <returns>primeiro nome ou nulo se não houver pessoa logada</returns>
        public string? GetPrimeiroNome()
        {
            var idPessoa = GetIdPessoa();
            var nome = idPessoa == null ? null : pessoaService.Get(idPessoa.Value)?.Nome;
            if (string.IsNullOrWhiteSpace(nome))
                return null;

            return nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        }
    }
}
