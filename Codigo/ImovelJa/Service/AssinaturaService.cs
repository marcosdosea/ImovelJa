using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service
{
    public class AssinaturaService : IAssinaturaService
    {
        private readonly ImovelJaContext context;
        private readonly ICobrancaService cobrancaService;

        public AssinaturaService(ImovelJaContext context, ICobrancaService cobrancaService)
        {
            this.context = context;
            this.cobrancaService = cobrancaService;
        }

        /// <summary>
        /// Registra a primeira assinatura de um plano para a pessoa, depois de o pagamento ser autorizado
        /// </summary>
        /// <param name="assinatura">dados da assinatura</param>
        /// <returns>id da assinatura criada</returns>
        /// <exception cref="ServiceException">pessoa já possui assinatura, plano não encontrado ou inativo, ou pagamento não autorizado</exception>
        public uint Create(Assinatura assinatura)
        {
            if (context.Assinaturas.Any(a => a.IdPessoa == assinatura.IdPessoa))
                throw new ServiceException("A pessoa já possui uma assinatura. Para trocar de plano, altere a assinatura.");

            var plano = ObterPlanoAtivo(assinatura.IdPlano);
            Cobrar(assinatura.IdPessoa, plano);
            IniciarPeriodo(assinatura);

            context.Add(assinatura);
            context.SaveChanges();
            return assinatura.Id;
        }

        /// <summary>
        /// Troca o plano da assinatura (upgrade ou downgrade) ou reativa uma assinatura cancelada,
        /// depois de o pagamento do novo período ser autorizado
        /// </summary>
        /// <param name="assinatura">dados da assinatura, com o novo plano</param>
        /// <exception cref="ServiceException">assinatura não encontrada, plano não encontrado ou inativo, ou pagamento não autorizado</exception>
        public void Edit(Assinatura assinatura)
        {
            var atual = context.Assinaturas.Find(assinatura.Id)
                ?? throw new ServiceException("Assinatura não encontrada.");

            var plano = ObterPlanoAtivo(assinatura.IdPlano);
            Cobrar(atual.IdPessoa, plano);

            atual.IdPlano = assinatura.IdPlano;
            IniciarPeriodo(atual);

            context.SaveChanges();
        }

        /// <summary>
        /// Cancela a assinatura; os benefícios do plano continuam até a data da próxima cobrança (CSU09)
        /// </summary>
        /// <param name="id">id da assinatura</param>
        /// <exception cref="ServiceException">assinatura não encontrada, já cancelada ou de plano gratuito</exception>
        public void Cancel(uint id)
        {
            var assinatura = context.Assinaturas.Find(id)
                ?? throw new ServiceException("Assinatura não encontrada.");

            if (assinatura.Status == "C")
                throw new ServiceException("A assinatura já está cancelada.");

            // O plano gratuito é o ponto de partida de toda conta e não tem o que cancelar
            var plano = context.Planos.Find(assinatura.IdPlano);
            if (plano != null && plano.Valor == 0)
                throw new ServiceException($"O plano {plano.Nome} é gratuito e não pode ser cancelado.");

            assinatura.Status = "C";
            context.SaveChanges();
        }

        /// <summary>
        /// Busca uma assinatura pelo id
        /// </summary>
        /// <param name="id">id da assinatura</param>
        /// <returns>dados da assinatura ou nulo se não for encontrada</returns>
        public Assinatura? Get(uint id)
        {
            return context.Assinaturas.Find(id);
        }

        /// <summary>
        /// Busca todas as assinaturas cadastradas
        /// </summary>
        /// <returns>lista de assinaturas</returns>
        public IEnumerable<Assinatura> GetAll()
        {
            return context.Assinaturas.AsNoTracking();
        }

        /// <summary>
        /// Busca a assinatura de uma pessoa
        /// </summary>
        /// <param name="idPessoa">id da pessoa</param>
        /// <returns>dados da assinatura ou nulo se a pessoa não tiver assinatura</returns>
        public Assinatura? GetByPessoa(uint idPessoa)
        {
            return context.Assinaturas.AsNoTracking().FirstOrDefault(a => a.IdPessoa == idPessoa);
        }

        /// <summary>
        /// Busca o plano e verifica se ele está disponível para contratação (RN08)
        /// </summary>
        /// <param name="idPlano">id do plano</param>
        /// <returns>dados do plano</returns>
        /// <exception cref="ServiceException">plano não encontrado ou inativo</exception>
        private Plano ObterPlanoAtivo(uint idPlano)
        {
            var plano = context.Planos.Find(idPlano)
                ?? throw new ServiceException("Plano não encontrado.");

            if (plano.Status != "A")
                throw new ServiceException("Este plano não está disponível para contratação.");

            return plano;
        }

        /// <summary>
        /// Cobra o valor do plano no gateway de pagamento; plano gratuito não gera cobrança
        /// </summary>
        /// <param name="idPessoa">id da pessoa cobrada</param>
        /// <param name="plano">plano contratado</param>
        /// <exception cref="ServiceException">pagamento não autorizado</exception>
        private void Cobrar(uint idPessoa, Plano plano)
        {
            if (plano.Valor > 0 && !cobrancaService.Cobrar(idPessoa, plano.Valor))
                throw new ServiceException("Pagamento não autorizado. Verifique os dados de pagamento e tente novamente.");
        }

        /// <summary>
        /// Define a assinatura como ativa, com contratação hoje e próxima cobrança em um mês
        /// </summary>
        /// <param name="assinatura">dados da assinatura</param>
        private static void IniciarPeriodo(Assinatura assinatura)
        {
            assinatura.Status = "A";
            assinatura.DataContratacao = DateTime.Today;
            assinatura.DataProximaCobranca = DateTime.Today.AddMonths(1);
        }
    }
}