namespace UDX.Servicios.ServicioHTTP;

public interface IHttpService
{
    Task<HttpResp<TResp>> GetAsync<TResp>(string url, string? token = null);
    Task<HttpResp<byte[]>> GetBytesAsync(string url, string? token = null);
    Task<HttpResp<TResp>> PostAsync<TReq, TResp>(string url, TReq entidad, string? token = null);
    Task<HttpResp<object>> PostAsync<TReq>(string url, TReq entidad, string? token = null);
    Task<HttpResp<TResp>> PostMultipartAsync<TResp>(string url, MultipartFormDataContent content, string? token = null);
    Task<HttpResp<object>> PostMultipartAsync(string url, MultipartFormDataContent content, string? token = null);
    Task<HttpResp<TResp>> PutAsync<TReq, TResp>(string url, TReq entidad, string? token = null);
    Task<HttpResp<object>> PutAsync<TReq>(string url, TReq entidad, string? token = null);
    Task<HttpResp<TResp>> DeleteAsync<TResp>(string url, string? token = null);
    Task<HttpResp<object>> DeleteAsync(string url, string? token = null);
}
