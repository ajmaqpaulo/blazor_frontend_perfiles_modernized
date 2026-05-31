namespace Perfiles.Entidades;

/// <summary>
/// Entidad de empleado. Mantiene el shape de la legacy `EmpleadoEntidad`
/// (los nombres de propiedades coinciden con los nombres de las columnas
/// devueltas por los stored procs SP_SSASA_EMPLEADO_*).
/// </summary>
public sealed class Empleado
{
    public int IdEmpleado { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Dpi { get; set; } = string.Empty;
    public DateTime FechaNacimiento { get; set; }
    public int Edad { get; set; }
    public string Sexo { get; set; } = string.Empty;
    public DateTime FechaIngreso { get; set; }
    public int AniosLaborando { get; set; }
    public int MesesLaborando { get; set; }
    public int DiasLaborando { get; set; }
    public string? Direccion { get; set; }
    public string? Nit { get; set; }
    public int IdDepartamento { get; set; }
    public string NombreDepartamento { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public string? UsuarioCreacion { get; set; }
    public string? UsuarioModificacion { get; set; }
}

public sealed record CambioEstadoEmpleadoRequest(bool Activo, string? UsuarioModificacion);

public sealed record FiltroReporteEmpleado(
    int? IdDepartamento,
    DateTime? FechaIngresoDesde,
    DateTime? FechaIngresoHasta,
    int Estado);
