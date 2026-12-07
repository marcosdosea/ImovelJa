using Core;
using ImovelJaWeb.Models;
using Mapster;

namespace ImovelJaWeb.Mappers
{
    public class PessoaMapper
    {
        public static PessoaViewModel ToViewModel(Pessoa pessoa)
        {
            var viewModel = pessoa.Adapt<PessoaViewModel>();
            viewModel.Plano = pessoa.Assinatura?.Status == "A"
                ? pessoa.Assinatura.IdPlanoNavigation?.Nome
                : null;
            return viewModel;
        }

        public static Pessoa ToEntity(PessoaViewModel pessoaViewModel)
        {
            return pessoaViewModel.Adapt<Pessoa>();
        }

        public static IEnumerable<PessoaViewModel> ToViewModel(IEnumerable<Pessoa> pessoas)
        {
            return pessoas.Select(ToViewModel);
        }

        public static IEnumerable<Pessoa> ToEntity(IEnumerable<PessoaViewModel> pessoaViewModel)
        {
            return pessoaViewModel.Adapt<IEnumerable<Pessoa>>();
        }
    }
}
