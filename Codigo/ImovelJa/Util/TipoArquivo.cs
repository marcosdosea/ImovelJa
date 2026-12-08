namespace Util
{
    /// <summary>
    /// Tipos de arquivo suportados pela validação por assinatura (magic bytes)
    /// </summary>
    [Flags]
    public enum TipoArquivo
    {
        Pdf = 1,
        Jpg = 2,
        Png = 4
    }
}
