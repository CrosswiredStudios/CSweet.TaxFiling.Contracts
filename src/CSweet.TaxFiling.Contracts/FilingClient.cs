using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CSweet.TaxFiling.Contracts;

public sealed class FilingException(HttpStatusCode status, string code) : Exception(code)
{
    public HttpStatusCode Status { get; } = status;
    public string Code { get; } = code;
}

// One long-lived client per authority and principal. No global account, ambient
// cookies, automatic redirect, endpoint discovery or automatic submission retry.
public sealed class FilingClient : IDisposable
{
    private readonly HttpClient http;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter<Phase>(allowIntegerValues: false) },
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true
    };

    public FilingClient(Uri origin, Guid instance, string token, bool localTest = false)
    {
        if (!origin.IsAbsoluteUri || origin.AbsolutePath != "/" || origin.Query != "" || origin.Fragment != "" ||
            origin.UserInfo != "" || instance == Guid.Empty || token.Length != 64 || !token.All(char.IsAsciiHexDigit) ||
            origin.Scheme != Uri.UriSchemeHttps && !(localTest && origin.Scheme == Uri.UriSchemeHttp &&
                IPAddress.TryParse(origin.Host.Trim('[', ']'), out var ip) && IPAddress.IsLoopback(ip)))
            throw new ArgumentException("Choose an HTTPS origin, instance and credential. Local tests require a literal loopback address.");
        http = new(new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, UseProxy = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(3)
        }) { BaseAddress = origin, Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 512 * 1024 };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        http.DefaultRequestHeaders.Add(Protocol.InstanceHeader, instance.ToString("D"));
    }

    public Task<ServiceInfo> InfoAsync(CancellationToken ct = default) => Send<ServiceInfo>("/info", null, ct);
    public Task<Receipt> StageAsync(StageRequest input, CancellationToken ct = default) =>
        Send<Receipt>("/submissions", input, ct);
    public Task<Receipt> ReadAsync(Guid id, CancellationToken ct = default) =>
        Send<Receipt>($"/submissions/{id:D}", null, ct);
    public Task<Receipt> ApproveAsync(Guid id, Approval approval, CancellationToken ct = default) =>
        Send<Receipt>($"/submissions/{id:D}/approve", approval, ct);
    public Task<Receipt> CancelAsync(Guid id, CancellationToken ct = default) =>
        Send<Receipt>($"/submissions/{id:D}/cancel", new { }, ct);
    public Task<Receipt> ReconcileAsync(Guid id, CancellationToken ct = default) =>
        Send<Receipt>($"/submissions/{id:D}/reconcile", new { }, ct);
    public Task<ChangePage> ChangesAsync(long after = 0, CancellationToken ct = default) =>
        Send<ChangePage>(FormattableString.Invariant($"/changes?after={after}"), null, ct);

    private async Task<T> Send<T>(string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, Protocol.Root + path);
        if (body != null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            string? code = null;
            if (response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                try { code = (await response.Content.ReadFromJsonAsync<Failure>(Json, ct))?.Code; }
                catch (JsonException) { }
            }
            throw new FilingException(response.StatusCode,
                code is { Length: > 0 and < 65 } && code.All(c => char.IsAsciiLetter(c) || c == '_') ? code : "request_failed");
        }
        return await response.Content.ReadFromJsonAsync<T>(Json, ct) ?? throw new InvalidDataException();
    }

    public void Dispose() => http.Dispose();
}
