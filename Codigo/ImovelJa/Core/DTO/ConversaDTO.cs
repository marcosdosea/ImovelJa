using System;

namespace Core.DTO
{
    /// <summary>
    /// Uma conversa de uma pessoa com outra, sobre um imóvel
    /// </summary>
    public class ConversaDTO
    {
        public uint IdPessoa { get; set; }

        public uint? IdImovel { get; set; }

        public string Texto { get; set; } = string.Empty;

        public DateTime? DataEnvio { get; set; }

        public int QuantidadeNaoLidas { get; set; }
    }
}
