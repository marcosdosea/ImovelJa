using System;
using System.Collections.Generic;
using System.Text;

namespace Core.DTO
{
    /// <summary>
    /// Critérios opcionais da busca pública de imóveis
    /// </summary>
    public class ImovelFiltroDTO
    {
        public const int PaginaPadrao = 1;
        public const int TamanhoPaginaPadrao = 10;
        public const int TamanhoPaginaMaximo = 50;

        public string? Termo { get; set; }
        public string? Localizacao { get; set; }
        public List<string>? Tipos { get; set; }
        public decimal? ValorMinimo { get; set; }
        public decimal? ValorMaximo { get; set; }
        public uint? QuantidadeQuartos { get; set; }
        public decimal? AreaMinima { get; set; }
        public decimal? AreaMaxima { get; set; }

        /// <summary>
        /// Página da consulta, começando em 1
        /// </summary>
        public int Pagina { get; set; }

        /// <summary>
        /// Quantidade de imóveis por página
        /// </summary>
        public int TamanhoPagina { get; set; }
    }
}
