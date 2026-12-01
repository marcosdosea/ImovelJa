using System;
using System.Collections.Generic;
using System.Text;
using Core.DTO;

namespace Core.Service
{
    public interface IImovelService
    {
        uint Create(Imovel imovel);
        void Edit(Imovel imovel);
        void Edit(Imovel imovel, IEnumerable<FotoImovel> fotos);
        void Delete(uint id);
        Imovel? Get(uint id);
        IEnumerable<FotoImovel> GetFotos(uint idImovel);
        Imovel? GetPublico(uint id);
        Imovel? GetDoProprietario(uint id, uint idPessoa);
        IEnumerable<Imovel> GetAll();
        IEnumerable<Imovel> GetByProprietario(uint idPessoa);
        IEnumerable<Imovel> GetByValidacao(string statusValidacao);
        IEnumerable<Imovel> GetByFiltro(ImovelFiltroDTO filtro);
        void Approve(uint id, bool aprovado);
        void Pause(uint id, bool pausado);
    }
}
