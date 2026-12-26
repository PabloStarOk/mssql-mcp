namespace MssqlMcp.Application.Results;

// Permite a la capa de servidor convertir excepciones de una tecnología concreta (SqlClient) en un Error
// sin conocer esa tecnología: la implementación vive en Infrastructure.
internal interface IExceptionMapper
{
    // true si reconoce la excepción; entonces error contiene el resultado.
    bool TryMap(Exception exception, out Error error);
}
