namespace ImovelJaAPI.Tests;

/// <summary>
/// Leitura das respostas da API usadas nos testes
/// </summary>
public static class RespostaApi
{
    /// <summary>
    /// Lê a propriedade "mensagem" do objeto devolvido pela API em respostas de erro
    /// </summary>
    /// <param name="valor">valor do resultado (ObjectResult.Value)</param>
    /// <returns>texto da mensagem</returns>
    public static string MensagemDe(object? valor)
    {
        Assert.IsNotNull(valor);
        var propriedade = valor.GetType().GetProperty("mensagem");
        Assert.IsNotNull(propriedade);
        return Assert.IsInstanceOfType<string>(propriedade.GetValue(valor));
    }
}
