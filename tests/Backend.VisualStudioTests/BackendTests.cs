using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ProgramaConcentracion.Backend.VisualStudioTests;

[TestClass]
[DoNotParallelize]
public sealed class BackendTests
{
    [TestMethod, TestCategory("Backend"), TestCategory("Verificación de correo")]
    public Task Verificacion_NormalizaCorreoGeneraCodigoYConfirmaHash() => EjecutarEscenarioAsync("ProbarVerificacionAsync");

    [TestMethod, TestCategory("Backend"), TestCategory("Registro de cuenta")]
    public Task Registro_ValidaNombreHashYConflictosAntesDePersistir() => EjecutarEscenarioAsync("ProbarRegistroAsync");

    [TestMethod, TestCategory("Backend"), TestCategory("Recuperación de cuenta")]
    public Task Recuperacion_NoRevelaExistenciaYActualizaSoloConCodigoValido() => EjecutarEscenarioAsync("ProbarRecuperacionAsync");

    [TestMethod, TestCategory("Backend"), TestCategory("Contratos de API")]
    public Task API_ConservaValidacionesEnLosModelosDeSolicitud() => EjecutarEscenarioAsync("ProbarContratos");

    private static async Task EjecutarEscenarioAsync(string nombre)
    {
        Assembly suite = Assembly.Load("Backend.Tests");
        Type tipo = suite.GetType("PruebasBackend", throwOnError: true)!;
        object instancia = Activator.CreateInstance(tipo, nonPublic: true)!;
        MethodInfo metodo = tipo.GetMethod(nombre, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new AssertFailedException($"No existe el escenario {nombre}.");
        try
        {
            object? resultado = metodo.Invoke(instancia, null);
            if (resultado is Task tarea) await tarea;
        }
        catch (TargetInvocationException ex) when (ex.InnerException != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }
}
