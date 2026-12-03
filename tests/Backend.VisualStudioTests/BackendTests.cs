using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ProgramaConcentracion.Backend.VisualStudioTests;

[TestClass]
public sealed class BackendTests
{
    [TestMethod]
    public async Task ExistingBackendServiceSuite_Passes()
    {
        Assembly suite = Assembly.Load("Backend.Tests");
        MethodInfo entryPoint = suite.EntryPoint ?? throw new AssertFailedException("Backend.Tests no tiene punto de entrada.");
        object? result = entryPoint.Invoke(null, entryPoint.GetParameters().Length == 0 ? null : [Array.Empty<string>()]);
        if (result is Task task) await task;
    }
}
