using System.Net;

namespace UDX.Servicios.ServicioHTTP;

public class HttpResp<TResp>
{
    private string? _mensaje;

    public bool Error { get; set; }
    public TResp? Respuesta { get; set; }
    public HttpResponseMessage? Response { get; set; }
    public HttpStatusCode? StatusCode { get; set; }
    public string? CuerpoError { get; set; }

    public string? Mensaje
    {
        get => !string.IsNullOrEmpty(_mensaje) ? _mensaje : ObtenerError();
        set => _mensaje = value;
    }

    public HttpResp(
        TResp? dato,
        bool error,
        HttpResponseMessage? response,
        string? mensaje = null,
        string? cuerpoError = null)
    {
        Respuesta = dato;
        Error = error;
        Response = response;
        StatusCode = response?.StatusCode;
        _mensaje = mensaje;
        CuerpoError = cuerpoError;
    }

    public string ObtenerError()
    {
        if (!string.IsNullOrEmpty(_mensaje))
        {
            return _mensaje;
        }

        var statusCode = StatusCode ?? Response?.StatusCode;
        if (statusCode == null)
        {
            return "No se obtuvo respuesta del servidor.";
        }

        var code = (int)statusCode.Value;
        if (code >= 200 && code <= 299)
        {
            return string.Empty;
        }

        return statusCode.Value switch
        {
            HttpStatusCode.BadRequest => "Los datos enviados no son válidos.",
            HttpStatusCode.Unauthorized => "No autorizado. Iniciá sesión nuevamente.",
            HttpStatusCode.Forbidden => "No tenés permisos para realizar esta acción.",
            HttpStatusCode.NotFound => "El recurso solicitado no fue encontrado.",
            HttpStatusCode.Conflict => "Conflicto con el estado actual del recurso.",
            HttpStatusCode.InternalServerError => "Error interno del servidor.",
            _ => $"Error en la solicitud. Código: {code}"
        };
    }
}
