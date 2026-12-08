using System;
using System.Collections.Generic;
using System.Text;
using Core.DTO;

namespace Core.Service
{
    public interface IMensagemService
    {
        uint Create(Mensagem mensagem);
        Mensagem? Get(uint id);
        IEnumerable<Mensagem> GetAll();
        IEnumerable<Mensagem> GetByPessoa(uint idPessoa);
        IEnumerable<Mensagem> GetConversa(uint idPessoa, uint idOutraPessoa);
        IEnumerable<Mensagem> GetConversa(uint idPessoa, uint idOutraPessoa, uint? idImovel);
        IEnumerable<ConversaDTO> GetConversas(uint idPessoa);
        void MarcarComoLidas(uint idPessoa, uint idOutraPessoa, uint? idImovel);
    }
}
