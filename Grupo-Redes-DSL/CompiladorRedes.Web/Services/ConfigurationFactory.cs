using CompiladorRedes.Core;
using CompiladorRedes.Web.Models;

namespace CompiladorRedes.Web.Services;

public static class ConfigurationFactory
{
    /// <summary>Crea el registro de historial (y sus errores) a partir del resultado del compilador.</summary>
    public static GeneratedConfiguration Create(CompileResult result, string source, int? deviceId, string user)
    {
        var names = result.Ast is null ? "" : string.Join(", ", result.Ast.Devices.Select(d => d.Name));
        if (names.Length > 200) names = names[..200];

        return new GeneratedConfiguration
        {
            DeviceId = deviceId,
            DeviceNames = names,
            SourceCode = source,
            CiscoConfig = result.CiscoConfig,
            JsonConfig = result.JsonConfig,
            Success = result.Success,
            CreatedBy = user,
            Errors = result.Errors.Select(e => new CompilationError
            {
                Phase = e.Phase.ToString(),
                Line = e.Line,
                Message = e.Message.Length > 500 ? e.Message[..500] : e.Message,
            }).ToList(),
        };
    }
}
