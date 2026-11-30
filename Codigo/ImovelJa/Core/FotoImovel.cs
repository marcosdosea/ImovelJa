using System;
using System.Collections.Generic;

namespace Core;

public partial class FotoImovel
{
    public uint Id { get; set; }

    public byte[] Arquivo { get; set; } = null!;

    /// <summary>
    /// VERSÃO REDUZIDA DA IMAGEM, EXIBIDA NOS CARDS
    /// </summary>
    public byte[]? ArquivoMiniatura { get; set; }

    /// <summary>
    /// POSIÇÃO DA FOTO NO ANÚNCIO
    /// </summary>
    public uint OrdemExibicao { get; set; }

    public uint IdImovel { get; set; }

    public virtual Imovel IdImovelNavigation { get; set; } = null!;
}
