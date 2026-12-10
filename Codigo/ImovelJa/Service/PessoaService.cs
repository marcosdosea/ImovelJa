using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service
{
    public class PessoaService : IPessoaService
    {
        private readonly ImovelJaContext context;

        public PessoaService(ImovelJaContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Cria a conta de uma pessoa (CSU10). Se o CPF ou CNPJ já pertencer a uma pessoa cadastrada como inquilina
        /// por um proprietário, sem conta, completa esse cadastro em vez de criar outro (RN04).
        /// A conta começa com a assinatura ativa no plano Básico, que é gratuito
        /// </summary>
        /// <param name="pessoa">dados da pessoa</param>
        /// <returns>id da pessoa criada ou completada</returns>
        /// <exception cref="ServiceException">e-mail não informado, campos obrigatórios do tipo de pessoa ausentes, e-mail, CPF ou CNPJ já cadastrado ou plano Básico não cadastrado</exception>
        public uint Create(Pessoa pessoa)
        {
            var cadastrada = ConferirCadastro(pessoa);
            pessoa.Status = cadastrada?.Status ?? "A";
            pessoa.DataCadastro = DateTime.Now;

            if (cadastrada == null)
                context.Add(pessoa);
            else
                context.Update(pessoa);

            if (cadastrada == null || !context.Assinaturas.Any(a => a.IdPessoa == pessoa.Id))
            {
                context.Add(new Assinatura
                {
                    IdPessoaNavigation = pessoa,
                    IdPlano = ObterPlanoBasico().Id,
                    Status = "A",
                    DataContratacao = DateTime.Today,
                    DataProximaCobranca = DateTime.Today.AddMonths(1)
                });
            }

            context.SaveChanges();
            return pessoa.Id;
        }

        /// <summary>
        /// Edita os dados cadastrais da pessoa, mantendo a situação da conta
        /// </summary>
        /// <param name="pessoa">dados da pessoa</param>
        /// <exception cref="ServiceException">pessoa não encontrada, campos obrigatórios ausentes ou e-mail, CPF ou CNPJ já cadastrado</exception>
        public void Edit(Pessoa pessoa)
        {
            var atual = context.Pessoas.AsNoTracking().FirstOrDefault(p => p.Id == pessoa.Id)
                ?? throw new ServiceException("Pessoa não encontrada.");

            VerificarDados(pessoa);
            pessoa.Status = atual.Status;
            pessoa.DataCadastro = atual.DataCadastro;

            context.Update(pessoa);
            context.SaveChanges();
        }

        /// <summary>
        /// Busca uma pessoa pelo id, incluindo sua assinatura e plano
        /// </summary>
        /// <param name="id">id da pessoa</param>
        /// <returns>dados da pessoa ou nulo se não for encontrada</returns>
        public Pessoa? Get(uint id)
        {
            return context.Pessoas
                .Include(p => p.Assinatura)
                .ThenInclude(a => a!.IdPlanoNavigation)
                .FirstOrDefault(p => p.Id == id);
        }

        /// <summary>
        /// Busca todas as pessoas cadastradas
        /// </summary>
        /// <returns>lista de pessoas</returns>
        public IEnumerable<Pessoa> GetAll()
        {
            return context.Pessoas.AsNoTracking();
        }

        /// <summary>
        /// Busca todas pessoas cadastradas e possui email, incluindo assinatura e plano
        /// </summary>
        /// <returns>lista de pessoas</returns>
        public IEnumerable<Pessoa> GetUsuarios()
        {
            return context.Pessoas
                .Include(p => p.Assinatura)
                .ThenInclude(a => a!.IdPlanoNavigation)
                .AsNoTracking()
                .Where(p => p.Email != null);
        }
        /// <summary>
        /// Busca uma pessoa pelo CPF ou CNPJ
        /// </summary>
        /// <param name="documento">CPF ou CNPJ, somente números</param>
        /// <returns>dados da pessoa ou nulo se não for encontrada</returns>
        public Pessoa? GetByDocumento(string documento)
        {
            return context.Pessoas.AsNoTracking()
                .FirstOrDefault(p => p.Cpf == documento || p.Cnpj == documento);
        }

        /// <summary>
        /// Busca uma pessoa pelo e-mail, que é o login da conta
        /// </summary>
        /// <param name="email">e-mail da pessoa</param>
        /// <returns>dados da pessoa ou nulo se não for encontrada</returns>
        public Pessoa? GetByEmail(string email)
        {
            return context.Pessoas.AsNoTracking()
                .FirstOrDefault(p => p.Email == email);
        }

        /// <summary>
        /// Ativa ou bloqueia a conta de uma pessoa
        /// </summary>
        /// <param name="id">id da pessoa</param>
        /// <param name="ativo">verdadeiro para ativar, falso para bloquear</param>
        /// <exception cref="ServiceException">pessoa não encontrada</exception>
        public void Activate(uint id, bool ativo)
        {
            var pessoa = context.Pessoas.Find(id)
                ?? throw new ServiceException("Pessoa não encontrada.");

            pessoa.Status = ativo ? "A" : "B";
            context.SaveChanges();
        }

        /// <summary>
        /// Confere, sem gravar, se a pessoa pode criar a conta com esses dados. Usado antes de criar o login no Identity.
        /// Ajusta o objeto recebido como o Create faria: recebe o Id da pessoa sem conta com o mesmo documento (RN04)
        /// e fica sem o CPF ou o CNPJ do outro tipo de pessoa, para poder ser passado em seguida ao Create
        /// </summary>
        /// <param name="pessoa">dados da pessoa</param>
        /// <exception cref="ServiceException">e-mail não informado, campos obrigatórios do tipo de pessoa ausentes, e-mail, CPF ou CNPJ já cadastrado ou plano Básico não cadastrado</exception>
        public void VerificarCadastro(Pessoa pessoa)
        {
            ConferirCadastro(pessoa);
        }

        /// <summary>
        /// Aplica as regras do cadastro de conta e devolve a pessoa sem conta com o mesmo documento, se houver (RN04)
        /// </summary>
        private Pessoa? ConferirCadastro(Pessoa pessoa)
        {
            if (string.IsNullOrWhiteSpace(pessoa.Email))
                throw new ServiceException("Informe o e-mail.");

            string? documento = pessoa.Tipo == "F" ? pessoa.Cpf : pessoa.Cnpj;
            var cadastrada = string.IsNullOrWhiteSpace(documento) ? null : context.Pessoas.AsNoTracking()
                .FirstOrDefault(p => p.Cpf == documento || p.Cnpj == documento);

            if (cadastrada != null)
            {
                if (cadastrada.Email != null)
                    throw new ServiceException(pessoa.Tipo == "F" ? "CPF já cadastrado." : "CNPJ já cadastrado.");
                pessoa.Id = cadastrada.Id;
            }

            VerificarDados(pessoa);
            ObterPlanoBasico();
            return cadastrada;
        }

        /// <summary>
        /// Busca o plano Básico, em que toda conta nova começa
        /// </summary>
        /// <exception cref="ServiceException">plano Básico não cadastrado</exception>
        private Plano ObterPlanoBasico()
        {
            return context.Planos.AsNoTracking().FirstOrDefault(p => p.Nome == "Básico")
                ?? throw new ServiceException("Plano Básico não cadastrado.");
        }

        /// <summary>
        /// Verifica os campos obrigatórios conforme o tipo de pessoa (RN05) e a unicidade de e-mail, CPF e CNPJ
        /// </summary>
        /// <param name="pessoa">dados da pessoa</param>
        /// <exception cref="ServiceException">regra não cumprida</exception>
        private void VerificarDados(Pessoa pessoa)
        {
            if (pessoa.Tipo == "F")
            {
                if (string.IsNullOrWhiteSpace(pessoa.Cpf) || pessoa.DataNascimento == null)
                    throw new ServiceException("Pessoa física deve informar CPF e data de nascimento.");
                pessoa.Cnpj = null;
            }
            else if (pessoa.Tipo == "J")
            {
                if (string.IsNullOrWhiteSpace(pessoa.Cnpj))
                    throw new ServiceException("Pessoa jurídica deve informar CNPJ.");
                pessoa.Cpf = null;
                pessoa.DataNascimento = null;
            }
            else
            {
                throw new ServiceException("Tipo de pessoa inválido.");
            }

            if (pessoa.Email != null && context.Pessoas.Any(p => p.Email == pessoa.Email && p.Id != pessoa.Id))
                throw new ServiceException("E-mail já cadastrado.");

            if (pessoa.Cpf != null && context.Pessoas.Any(p => p.Cpf == pessoa.Cpf && p.Id != pessoa.Id))
                throw new ServiceException("CPF já cadastrado.");

            if (pessoa.Cnpj != null && context.Pessoas.Any(p => p.Cnpj == pessoa.Cnpj && p.Id != pessoa.Id))
                throw new ServiceException("CNPJ já cadastrado.");
        }
    }
}