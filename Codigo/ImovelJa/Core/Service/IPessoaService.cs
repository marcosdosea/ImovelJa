using System;
using System.Collections.Generic;
using System.Text;

namespace Core.Service
{
    public interface IPessoaService
    {
        uint Create(Pessoa pessoa);
        void VerificarCadastro(Pessoa pessoa);
        void Edit(Pessoa pessoa);
        Pessoa? Get(uint id);
        IEnumerable<Pessoa> GetAll();
        IEnumerable<Pessoa> GetUsuarios();
        Pessoa? GetByDocumento(string documento);
        Pessoa? GetByEmail(string email);
        void Activate(uint id, bool ativo);
    }
}
