using Core.Service;
using ImovelJaAPI.Mappers;
using ImovelJaAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace ImovelJaAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MensagensController : ControllerBase
    {
        private readonly IMensagemService mensagemService;

        public MensagensController(IMensagemService mensagemService)
        {
            this.mensagemService = mensagemService;
        }

        // POST: api/mensagens
        // TODO: trocar o IdPessoaEnviou recebido na requisição pelo usuário logado quando houver autenticação.
        [HttpPost]
        public ActionResult<uint> Post([FromBody] MensagemViewModel mensagem)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var id = mensagemService.Create(MensagemMapper.ToEntity(mensagem));
                return Ok(id);
            }
            catch (ServiceException ex)
            {
                return BadRequest(new { mensagem = ex.Message });
            }
        }
    }
}
