using System;
using System.Collections.Generic;

namespace Core;

public partial class Mensagem
{
    public uint Id { get; set; }

    public string Texto { get; set; } = null!;

    public DateTime DataEnvio { get; set; }

    /// <summary>
    /// NULA ENQUANTO A MENSAGEM NÃO FOR LIDA
    /// </summary>
    public DateTime? DataLeitura { get; set; }

    public uint IdPessoaEnviou { get; set; }

    public uint IdPessoaRecebeu { get; set; }

    /// <summary>
    /// IMÓVEL DO ANÚNCIO EM QUE A CONVERSA COMEÇOU
    /// </summary>
    public uint? IdImovel { get; set; }

    public virtual Imovel? IdImovelNavigation { get; set; }

    public virtual Pessoa IdPessoaEnviouNavigation { get; set; } = null!;

    public virtual Pessoa IdPessoaRecebeuNavigation { get; set; } = null!;
}
