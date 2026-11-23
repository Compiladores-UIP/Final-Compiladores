using System.Text.Encodings.Web;
using System.Text.Json;

namespace CompiladorRedes.Core;

/// <summary>Fase 4b (extra): misma información en formato JSON.</summary>
public static class JsonGenerator
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Generate(ProgramNode program)
    {
        var model = program.Devices.Select(d => new
        {
            hostname = d.Name,
            interfaces = d.Interfaces.Select(i => new
            {
                name = i.Name,
                ip = Ipv4.Normalize(i.Address),
                prefix = i.Prefix,
                mask = Ipv4.Format(Ipv4.Mask(i.Prefix)),
                description = i.Description,
                shutdown = i.Shutdown,
            }).ToList(),
            routes = d.Routes.Select(r => new
            {
                network = Ipv4.Normalize(r.Network),
                prefix = r.Prefix,
                mask = Ipv4.Format(Ipv4.Mask(r.Prefix)),
                nextHop = Ipv4.Normalize(r.NextHop),
            }).ToList(),
        }).ToList();

        return JsonSerializer.Serialize(model, Options);
    }
}
