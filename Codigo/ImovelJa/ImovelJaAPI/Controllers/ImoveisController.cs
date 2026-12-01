using Core.DTO;
using Core.Service;
using ImovelJaAPI.Mappers;
using ImovelJaAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImoveisController : ControllerBase
    {
        private readonly IImovelService imovelService;

        public ImoveisController(IImovelService imovelService)
        {
            this.imovelService = imovelService;
        }

        // GET: api/imoveis?termo=casa&localizacao=Itabaiana&tipos=C&tipos=A&valorMaximo=1500&pagina=1&tamanhoPagina=10
        [HttpGet]
        public ActionResult<PaginaDTO<ImovelViewModel>> Get([FromQuery] ImovelFiltroViewModel filtro)
        {
            NormalizarPaginacao(filtro);
            ValidarIntervalos(filtro);

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var pagina = imovelService.GetByFiltro(ImovelMapper.ToDTO(filtro));
            return Ok(new PaginaDTO<ImovelViewModel>
            {
                Itens = ImovelMapper.ToViewModel(pagina.Itens),
                Total = pagina.Total,
                Pagina = pagina.Pagina,
                TamanhoPagina = pagina.TamanhoPagina
            });
        }

        // GET: api/imoveis/5
        [HttpGet("{id}")]
        public ActionResult<ImovelViewModel> Get(uint id)
        {
            var imovel = imovelService.GetPublico(id);

            if (imovel == null)
            {
                return NotFound("Anúncio não encontrado.");
            }

            return Ok(ImovelMapper.ToViewModel(imovel));
        }

        private static void NormalizarPaginacao(ImovelFiltroViewModel filtro)
        {
            if (filtro.Pagina < ImovelFiltroDTO.PaginaPadrao)
                filtro.Pagina = ImovelFiltroDTO.PaginaPadrao;

            if (filtro.TamanhoPagina < 1)
                filtro.TamanhoPagina = ImovelFiltroDTO.TamanhoPaginaPadrao;
            else if (filtro.TamanhoPagina > ImovelFiltroDTO.TamanhoPaginaMaximo)
                filtro.TamanhoPagina = ImovelFiltroDTO.TamanhoPaginaMaximo;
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
