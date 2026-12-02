using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace UDX.Servicios.ServicioHTTP;

public class HttpService : IHttpService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;

    public HttpService(HttpClient http)
    {
        _http = http;
    }

    public async Task<HttpResp<TResp>> GetAsync<TResp>(string url, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Get, url, token);
        return await SendAsync<TResp>(request);
    }

    public async Task<HttpResp<byte[]>> GetBytesAsync(string url, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Get, url, token);
        try
        {
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var cuerpo = await response.Content.ReadAsStringAsync();
                return new HttpResp<byte[]>(null, true, response, null, cuerpo);
            }

            var bytes = await response.Content.ReadAsByteArrayAsync();
            return new HttpResp<byte[]>(bytes, false, response);
        }
        catch (HttpRequestException e)
        {
            return new HttpResp<byte[]>(null, true, null, e.Message);
        }
        catch (Exception e)
        {
            return new HttpResp<byte[]>(null, true, null, e.Message);
        }
    }

    public async Task<HttpResp<TResp>> PostAsync<TReq, TResp>(string url, TReq entidad, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Post, url, token, SerializeJson(entidad));
        return await SendAsync<TResp>(request);
    }

    public async Task<HttpResp<object>> PostAsync<TReq>(string url, TReq entidad, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Post, url, token, SerializeJson(entidad));
        return await SendWithoutBodyAsync(request);
    }

    public async Task<HttpResp<TResp>> PostMultipartAsync<TResp>(string url, MultipartFormDataContent content, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Post, url, token, content);
        try
        {
            return await SendAsync<TResp>(request);
        }
        finally
        {
            request.Content = null;
        }
    }

    public async Task<HttpResp<object>> PostMultipartAsync(string url, MultipartFormDataContent content, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Post, url, token, content);
        try
        {
            return await SendWithoutBodyAsync(request);
        }
        finally
        {
            request.Content = null;
        }
    }

    public async Task<HttpResp<TResp>> PutAsync<TReq, TResp>(string url, TReq entidad, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Put, url, token, SerializeJson(entidad));
        return await SendAsync<TResp>(request);
    }

    public async Task<HttpResp<object>> PutAsync<TReq>(string url, TReq entidad, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Put, url, token, SerializeJson(entidad));
        return await SendWithoutBodyAsync(request);
    }

    public async Task<HttpResp<TResp>> DeleteAsync<TResp>(string url, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Delete, url, token);
        return await SendAsync<TResp>(request);
    }

    public async Task<HttpResp<object>> DeleteAsync(string url, string? token = null)
    {
        using var request = CreateRequest(HttpMethod.Delete, url, token);
        return await SendWithoutBodyAsync(request);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string? token, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (content != null)
        {
            request.Content = content;
        }

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private static StringContent SerializeJson<TReq>(TReq entidad)
    {
        var json = JsonSerializer.Serialize(entidad);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    private async Task<HttpResp<TResp>> SendAsync<TResp>(HttpRequestMessage request)
    {
        HttpResponseMessage? response = null;
        try
        {
            response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var cuerpo = await response.Content.ReadAsStringAsync();
                return new HttpResp<TResp>(default, true, response, null, cuerpo);
            }

            var content = await response.Content.ReadAsStringAsync();

            if (typeof(TResp) == typeof(string))
            {
                return new HttpResp<TResp>((TResp)(object)content, false, response);
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                return new HttpResp<TResp>(default, false, response);
            }

            var dato = JsonSerializer.Deserialize<TResp>(content, JsonOptions);
            return new HttpResp<TResp>(dato, false, response);
        }
        catch (HttpRequestException e)
        {
            return new HttpResp<TResp>(default, true, response, e.Message);
        }
        catch (JsonException e)
        {
            return new HttpResp<TResp>(default, true, response, e.Message);
        }
        catch (Exception e)
        {
            return new HttpResp<TResp>(default, true, response, e.Message);
        }
        finally
        {
            response?.Dispose();
        }
    }

    private async Task<HttpResp<object>> SendWithoutBodyAsync(HttpRequestMessage request)
    {
        HttpResponseMessage? response = null;
        try
        {
            response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var cuerpo = await response.Content.ReadAsStringAsync();
                return new HttpResp<object>(null, true, response, null, cuerpo);
            }

            return new HttpResp<object>(null, false, response);
        }
        catch (HttpRequestException e)
        {
            return new HttpResp<object>(null, true, response, e.Message);
        }
        catch (Exception e)
        {
            return new HttpResp<object>(null, true, response, e.Message);
        }
        finally
        {
            response?.Dispose();
        }
    }
}
