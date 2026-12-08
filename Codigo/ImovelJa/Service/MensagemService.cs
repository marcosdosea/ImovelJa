using Core;
using Core.DTO;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service
{
    public class MensagemService : IMensagemService
    {
        private readonly ImovelJaContext context;

        public MensagemService(ImovelJaContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Registra uma nova mensagem enviada entre duas pessoas
        /// </summary>
        /// <param name="mensagem">dados da mensagem</param>
        /// <returns>id da mensagem criada</returns>
        /// <exception cref="ServiceException">mensagem em branco, destinatário não encontrado ou igual ao remetente</exception>
        public uint Create(Mensagem mensagem)
        {
            if (string.IsNullOrWhiteSpace(mensagem.Texto))
                throw new ServiceException("A mensagem não pode estar em branco.");

            if (mensagem.IdPessoaEnviou == mensagem.IdPessoaRecebeu)
                throw new ServiceException("O destinatário deve ser diferente do remetente.");

            if (!context.Pessoas.Any(p => p.Id == mensagem.IdPessoaRecebeu))
                throw new ServiceException("Destinatário não encontrado.");

            if (mensagem.IdImovel is not > 0)
                mensagem.IdImovel = null;
            else if (!context.Imovels.Any(i => i.Id == mensagem.IdImovel))
                throw new ServiceException("Imóvel não encontrado.");

            mensagem.DataEnvio = DateTime.Now;

            context.Add(mensagem);
            context.SaveChanges();
            return mensagem.Id;
        }

        /// <summary>
        /// Busca uma mensagem pelo id
        /// </summary>
        /// <param name="id">id da mensagem</param>
        /// <returns>dados da mensagem ou nulo se não for encontrada</returns>
        public Mensagem? Get(uint id)
        {
            return context.Mensagems.Find(id);
        }

        /// <summary>
        /// Busca todas as mensagens cadastradas
        /// </summary>
        /// <returns>lista de mensagens</returns>
        public IEnumerable<Mensagem> GetAll()
        {
            return context.Mensagems.AsNoTracking();
        }

        /// <summary>
        /// Busca as mensagens enviadas ou recebidas por uma pessoa, da mais antiga para a mais recente
        /// </summary>
        /// <param name="idPessoa">id da pessoa</param>
        /// <returns>lista de mensagens da pessoa</returns>
        public IEnumerable<Mensagem> GetByPessoa(uint idPessoa)
        {
            return context.Mensagems
                .Where(m => m.IdPessoaEnviou == idPessoa || m.IdPessoaRecebeu == idPessoa)
                .OrderBy(m => m.DataEnvio)
                .AsNoTracking();
        }

        /// <summary>
        /// Busca as mensagens trocadas entre duas pessoas, da mais antiga para a mais recente
        /// </summary>
        /// <param name="idPessoa">id de uma das pessoas</param>
        /// <param name="idOutraPessoa">id da outra pessoa</param>
        /// <returns>mensagens da conversa, ou vazia quando a conversa não pode existir</returns>
        public IEnumerable<Mensagem> GetConversa(uint idPessoa, uint idOutraPessoa)
        {
            if (idPessoa == 0 || idOutraPessoa == 0 || idPessoa == idOutraPessoa)
                return [];

            return context.Mensagems
                .Where(m =>
                    (m.IdPessoaEnviou == idPessoa && m.IdPessoaRecebeu == idOutraPessoa)
                    || (m.IdPessoaEnviou == idOutraPessoa && m.IdPessoaRecebeu == idPessoa))
                .OrderBy(m => m.DataEnvio)
                .AsNoTracking();
        }

        /// <summary>
        /// Busca as mensagens de uma conversa sobre um imóvel, da mais antiga para a mais recente.
        /// Sem imóvel, devolve só as mensagens que também não têm imóvel
        /// </summary>
        /// <param name="idPessoa">id de uma das pessoas</param>
        /// <param name="idOutraPessoa">id da outra pessoa</param>
        /// <param name="idImovel">imóvel da conversa, ou nulo quando a conversa não começou em um anúncio</param>
        /// <returns>mensagens da conversa, ou vazia quando a conversa não pode existir</returns>
        public IEnumerable<Mensagem> GetConversa(uint idPessoa, uint idOutraPessoa, uint? idImovel)
        {
            if (idPessoa == 0 || idOutraPessoa == 0 || idPessoa == idOutraPessoa)
                return [];

            var imovel = idImovel is > 0 ? idImovel : null;

            return context.Mensagems
                .Where(m =>
                    ((m.IdPessoaEnviou == idPessoa && m.IdPessoaRecebeu == idOutraPessoa)
                    || (m.IdPessoaEnviou == idOutraPessoa && m.IdPessoaRecebeu == idPessoa))
                    && m.IdImovel == imovel)
                .OrderBy(m => m.DataEnvio)
                .ThenBy(m => m.Id)
                .AsNoTracking();
        }

        /// <summary>
        /// Agrupa as conversas da pessoa pela outra pessoa e pelo imóvel, com a última mensagem de cada uma
        /// </summary>
        /// <param name="idPessoa">id da pessoa</param>
        /// <returns>conversas, da mais recente para a mais antiga</returns>
        public IEnumerable<ConversaDTO> GetConversas(uint idPessoa)
        {
            if (idPessoa == 0)
                return [];

            var mensagens = context.Mensagems
                .AsNoTracking()
                .Where(m => m.IdPessoaEnviou == idPessoa || m.IdPessoaRecebeu == idPessoa)
                .ToList();

            return mensagens
                .GroupBy(m =>
                {
                    var outra = m.IdPessoaEnviou == idPessoa ? m.IdPessoaRecebeu : m.IdPessoaEnviou;
                    return (Outra: outra, Imovel: m.IdImovel);
                })
                .Select(grupo =>
                {
                    var ultima = grupo.OrderByDescending(m => m.DataEnvio).ThenByDescending(m => m.Id).First();
                    return new ConversaDTO
                    {
                        IdPessoa = grupo.Key.Outra,
                        IdImovel = grupo.Key.Imovel,
                        Texto = ultima.Texto,
                        DataEnvio = ultima.DataEnvio,
                        QuantidadeNaoLidas = grupo.Count(m => m.IdPessoaRecebeu == idPessoa && m.DataLeitura == null)
                    };
                })
                .OrderByDescending(c => c.DataEnvio)
                .ToList();
        }

        /// <summary>
        /// Grava a data de leitura das mensagens que a pessoa recebeu nesta conversa e ainda não leu
        /// </summary>
        /// <param name="idPessoa">pessoa que abriu a conversa</param>
        /// <param name="idOutraPessoa">a outra pessoa da conversa</param>
        /// <param name="idImovel">imóvel da conversa, ou nulo quando não há anúncio</param>
        public void MarcarComoLidas(uint idPessoa, uint idOutraPessoa, uint? idImovel)
        {
            if (idPessoa == 0 || idOutraPessoa == 0 || idPessoa == idOutraPessoa)
                return;

            var imovel = idImovel is > 0 ? idImovel : null;
            var naoLidas = context.Mensagems
                .Where(m => m.IdPessoaRecebeu == idPessoa
                    && m.IdPessoaEnviou == idOutraPessoa
                    && m.IdImovel == imovel
                    && m.DataLeitura == null)
                .ToList();

            if (naoLidas.Count == 0)
                return;

            var agora = DateTime.Now;
            foreach (var mensagem in naoLidas)
                mensagem.DataLeitura = agora;

            context.SaveChanges();
        }
    }
}
