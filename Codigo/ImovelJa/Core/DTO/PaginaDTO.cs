using System;
using System.Collections.Generic;
using System.Text;

namespace Core.DTO
{
    /// <summary>
    /// Uma página de uma consulta e o total de registros que atendem ao filtro, para montar a navegação
    /// </summary>
    public class PaginaDTO<T>
    {
        public IEnumerable<T> Itens { get; set; } = new List<T>();

        public int Total { get; set; }

        public int Pagina { get; set; }

        public int TamanhoPagina { get; set; }
    }
}
