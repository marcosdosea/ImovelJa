using System.ComponentModel.DataAnnotations;


namespace Util
{
    /// <summary>
    /// Validação customizada para CNPJ numérico ou alfanumérico
    /// </summary>
    public class CnpjAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null || string.IsNullOrEmpty(value.ToString()))
                return true;
            return Methods.ValidarCnpj(value.ToString()!);
        }

        public string GetErrorMessage() =>
            $"CNPJ Inválido";
    }
}
