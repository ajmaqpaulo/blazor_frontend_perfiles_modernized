using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Perfiles.Comun.Excepciones;
using Perfiles.Datos.Repositorios;
using Perfiles.Entidades;
using Perfiles.Negocio.Servicios;
using Xunit;

namespace Perfiles.Negocio.Tests;

public class EmpleadoServiceTests
{
    private static Empleado EmpleadoValido() => new()
    {
        Dpi = "1234567890",
        Nombres = "Juan Perez",
        Direccion = "8va calle 12-34, zona 10",
        Nit = "8005551234",
        Sexo = "M",
        IdDepartamento = 1,
    };

    [Fact]
    public async Task InsertarAsync_DpiVacio_LanzaExcepcionValidacion()
    {
        var repo = new Mock<EmpleadoRepositorio>(MockBehavior.Loose, null!);
        var svc = new EmpleadoService(repo.Object, NullLogger<EmpleadoService>.Instance);
        var e = EmpleadoValido();
        e.Dpi = string.Empty;

        var ex = await Assert.ThrowsAsync<ExcepcionValidacion>(
            () => svc.InsertarAsync(e, "tester", CancellationToken.None));

        Assert.Contains(ex.Errores, err => err.Campo == nameof(Empleado.Dpi));
    }

    [Fact]
    public async Task InsertarAsync_SexoInvalido_LanzaExcepcionValidacion()
    {
        var repo = new Mock<EmpleadoRepositorio>(MockBehavior.Loose, null!);
        var svc = new EmpleadoService(repo.Object, NullLogger<EmpleadoService>.Instance);
        var e = EmpleadoValido();
        e.Sexo = "X";

        var ex = await Assert.ThrowsAsync<ExcepcionValidacion>(
            () => svc.InsertarAsync(e, "tester", CancellationToken.None));

        Assert.Contains(ex.Errores, err => err.Campo == nameof(Empleado.Sexo));
    }

    [Fact]
    public async Task InsertarAsync_NombresVacio_LanzaExcepcionValidacion()
    {
        var repo = new Mock<EmpleadoRepositorio>(MockBehavior.Loose, null!);
        var svc = new EmpleadoService(repo.Object, NullLogger<EmpleadoService>.Instance);
        var e = EmpleadoValido();
        e.Nombres = string.Empty;

        var ex = await Assert.ThrowsAsync<ExcepcionValidacion>(
            () => svc.InsertarAsync(e, "tester", CancellationToken.None));

        Assert.Contains(ex.Errores, err => err.Campo == nameof(Empleado.Nombres));
    }

    [Fact]
    public async Task ObtenerPorIdAsync_NoExiste_LanzaExcepcionNoEncontrado()
    {
        var repo = new Mock<EmpleadoRepositorio>(MockBehavior.Loose, null!);
        repo
            .Setup(r => r.ObtenerAsync(
                It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Empleado>());

        var svc = new EmpleadoService(repo.Object, NullLogger<EmpleadoService>.Instance);

        await Assert.ThrowsAsync<ExcepcionNoEncontrado>(
            () => svc.ObtenerPorIdAsync(99, CancellationToken.None));
    }
}
