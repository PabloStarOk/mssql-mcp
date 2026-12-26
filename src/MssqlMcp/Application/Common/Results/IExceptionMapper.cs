namespace MssqlMcp.Application.Common.Results;

/// <summary>
/// Permite a la capa de servidor convertir excepciones de una tecnología concreta (SqlClient) en un Error
/// sin conocer esa tecnología: la implementación vive en Infrastructure.
/// </summary>
internal interface IExceptionMapper
{
    /// <summary>
    /// true si reconoce la excepción; entonces error contiene el resultado.
    /// </summary>
    bool TryMap(Exception exception, out Error error);
}
