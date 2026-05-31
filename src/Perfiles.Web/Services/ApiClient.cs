using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Perfiles.Comun;
using Perfiles.Entidades;

namespace Perfiles.Web.Services;

/// <summary>
/// Reemplaza ApiRequestHelper.cs del legacy (WebRequest sincrono + Session["Token"]).
/// HttpClient async + manejo de RespuestaApi&lt;T&gt; + token desde claims.
/// </summary>
public sealed class ApiClient
{
    private readonly HttpClient _http;
    private readonly TokenStore _tokens;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public ApiClient(HttpClient http, TokenStore tokens)
    {
        _http = http;
        _tokens = tokens;
    }

    private void Aplicar()
    {
        var t = _tokens.Token;
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(t)
            ? null
            : new AuthenticationHeaderValue("Bearer", t);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        Aplicar();
        var resp = await _http.PostAsJsonAsync("/api/autenticacion/login", req, JsonOpts, ct);
        var body = await resp.Content.ReadFromJsonAsync<RespuestaApi<LoginResponse>>(JsonOpts, ct)
                   ?? throw new InvalidOperationException("Respuesta vacia del API.");
        if (!body.Exito || body.Datos is null)
            throw new InvalidOperationException(body.Mensaje);
        return body.Datos;
    }

    public async Task<IReadOnlyList<Empleado>> ListarEmpleadosAsync(
        string? nombre, int? idDepartamento, int estado, CancellationToken ct)
    {
        Aplicar();
        // Only include parameters that have a value so empty strings do not
        // collide with Minimal API's nullable-int model binding (which rejects
        // "" with "Failed to bind parameter ...").
        var parts = new List<string> { $"estado={estado}" };
        if (!string.IsNullOrWhiteSpace(nombre))
            parts.Add($"nombre={Uri.EscapeDataString(nombre)}");
        if (idDepartamento.HasValue)
            parts.Add($"idDepartamento={idDepartamento.Value}");

        var body = await _http.GetFromJsonAsync<RespuestaApi<List<Empleado>>>(
            "/api/empleado/?" + string.Join("&", parts), JsonOpts, ct);
        return body?.Datos ?? new List<Empleado>();
    }

    public async Task<Empleado?> ObtenerEmpleadoAsync(int id, CancellationToken ct)
    {
        Aplicar();
        var body = await _http.GetFromJsonAsync<RespuestaApi<Empleado>>(
            $"/api/empleado/{id}", JsonOpts, ct);
        return body?.Datos;
    }

    public async Task<bool> GuardarEmpleadoAsync(Empleado empleado, CancellationToken ct)
    {
        Aplicar();
        var resp = empleado.IdEmpleado == 0
            ? await _http.PostAsJsonAsync("/api/empleado/", empleado, JsonOpts, ct)
            : await _http.PutAsJsonAsync($"/api/empleado/{empleado.IdEmpleado}", empleado, JsonOpts, ct);
        if (resp.IsSuccessStatusCode) return true;

        // Surface the actual API error: { exito, mensaje, error: { codigo, mensaje, errores: [{ campo, mensaje }] } }
        try
        {
            var body = await resp.Content.ReadFromJsonAsync<RespuestaApi<object>>(JsonOpts, ct);
            var lines = new List<string>();
            if (!string.IsNullOrWhiteSpace(body?.Mensaje)) lines.Add(body!.Mensaje);
            if (body?.Error?.Errores is { Count: > 0 } campos)
            {
                foreach (var e in campos) lines.Add($"- {e.Campo}: {e.Mensaje}");
            }
            throw new InvalidOperationException(string.Join("\n", lines));
        }
        catch (InvalidOperationException) { throw; }
        catch
        {
            throw new InvalidOperationException($"API respondio {(int)resp.StatusCode} sin detalle.");
        }
    }

    public async Task<bool> CambiarEstadoEmpleadoAsync(int id, bool activo, CancellationToken ct)
    {
        Aplicar();
        var body = new { activo, usuarioModificacion = "ajmaq" };
        var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/empleado/{id}/estado")
        {
            Content = JsonContent.Create(body, options: JsonOpts),
        };
        var resp = await _http.SendAsync(req, ct);
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> EliminarEmpleadoAsync(int id, CancellationToken ct)
    {
        Aplicar();
        var resp = await _http.DeleteAsync($"/api/empleado/{id}", ct);
        return resp.IsSuccessStatusCode;
    }

    /// <summary>Lista activos por defecto; usar estado=0 para todos, 2 para inactivos.</summary>
    public async Task<IReadOnlyList<Departamento>> ListarDepartamentosAsync(CancellationToken ct, int estado = 1)
    {
        Aplicar();
        var body = await _http.GetFromJsonAsync<RespuestaApi<List<Departamento>>>(
            $"/api/departamento/?estado={estado}", JsonOpts, ct);
        return body?.Datos ?? new List<Departamento>();
    }

    public async Task<Departamento?> ObtenerDepartamentoAsync(int id, CancellationToken ct)
    {
        Aplicar();
        var body = await _http.GetFromJsonAsync<RespuestaApi<Departamento>>(
            $"/api/departamento/{id}", JsonOpts, ct);
        return body?.Datos;
    }

    public async Task<bool> GuardarDepartamentoAsync(Departamento d, CancellationToken ct)
    {
        Aplicar();
        var resp = d.IdDepartamento == 0
            ? await _http.PostAsJsonAsync("/api/departamento/", d, JsonOpts, ct)
            : await _http.PutAsJsonAsync($"/api/departamento/{d.IdDepartamento}", d, JsonOpts, ct);
        if (resp.IsSuccessStatusCode) return true;

        try
        {
            var body = await resp.Content.ReadFromJsonAsync<RespuestaApi<object>>(JsonOpts, ct);
            throw new InvalidOperationException(body?.Mensaje ?? $"API respondio {(int)resp.StatusCode}.");
        }
        catch (InvalidOperationException) { throw; }
        catch
        {
            throw new InvalidOperationException($"API respondio {(int)resp.StatusCode}.");
        }
    }

    public async Task<bool> CambiarEstadoDepartamentoAsync(int id, bool activo, CancellationToken ct)
    {
        Aplicar();
        var body = new { activo, usuarioModificacion = _tokens.NombreUsuario ?? "sistema" };
        var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/departamento/{id}/estado")
        {
            Content = JsonContent.Create(body, options: JsonOpts),
        };
        var resp = await _http.SendAsync(req, ct);
        return resp.IsSuccessStatusCode;
    }

    public async Task<IReadOnlyList<Empleado>> ReporteEmpleadosAsync(
        int? idDepartamento, DateTime? fechaIngresoDesde, DateTime? fechaIngresoHasta, int estado, CancellationToken ct)
    {
        Aplicar();
        var parts = new List<string> { $"estado={estado}" };
        if (idDepartamento.HasValue) parts.Add($"idDepartamento={idDepartamento.Value}");
        if (fechaIngresoDesde.HasValue) parts.Add($"fechaDesde={fechaIngresoDesde.Value:yyyy-MM-dd}");
        if (fechaIngresoHasta.HasValue) parts.Add($"fechaHasta={fechaIngresoHasta.Value:yyyy-MM-dd}");

        var body = await _http.GetFromJsonAsync<RespuestaApi<ReporteEmpleadoResult>>(
            "/api/empleado/reporte?" + string.Join("&", parts), JsonOpts, ct);
        return body?.Datos?.Datos ?? new List<Empleado>();
    }

    private sealed class ReporteEmpleadoResult
    {
        public List<Empleado> Datos { get; set; } = new();
        public int TotalRegistros { get; set; }
    }
}
