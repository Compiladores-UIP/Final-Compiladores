using System.Text;
using CompiladorRedes.Web.Models;

namespace CompiladorRedes.Web.Services;

/// <summary>Convierte un dispositivo del inventario (BD) otra vez a código DSL, para compilarlo.</summary>
public static class DslBuilder
{
    public static string FromDevice(Device d)
    {
        var sb = new StringBuilder();
        sb.Append("EQUIPO ").Append(d.Name).Append(" {\n");

        foreach (var i in d.Interfaces.OrderBy(x => x.Name))
        {
            sb.Append($"  PUERTO {i.Name} IP {i.IpAddress}/{i.PrefixLength}");
            if (!string.IsNullOrWhiteSpace(i.Description))
            {
                var clean = i.Description.Replace("\"", "'").Replace("\r", " ").Replace("\n", " ");
                sb.Append($" DESCRIPCION \"{clean}\"");
            }
            if (i.IsShutdown) sb.Append(" APAGADA");
            sb.Append('\n');
        }

        foreach (var r in d.Routes.OrderBy(x => x.Network))
            sb.Append($"  CAMINO {r.Network}/{r.PrefixLength} VIA {r.NextHop}\n");

        sb.Append("}\n");
        return sb.ToString();
    }
}
