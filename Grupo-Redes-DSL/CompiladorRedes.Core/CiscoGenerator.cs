using System.Text;

namespace CompiladorRedes.Core;

/// <summary>Fase 4a: genera la configuración estilo Cisco IOS desde el AST validado.</summary>
public static class CiscoGenerator
{
    public static string Generate(ProgramNode program)
    {
        var sb = new StringBuilder();
        void Line(string text) => sb.Append(text).Append('\n');

        for (int idx = 0; idx < program.Devices.Count; idx++)
        {
            var d = program.Devices[idx];
            if (idx > 0) Line("!");
            Line($"! ---- {d.Name} ----");
            Line($"hostname {d.Name}");

            foreach (var i in d.Interfaces)
            {
                Line($"interface {i.Name.ToLowerInvariant()}");
                if (!string.IsNullOrWhiteSpace(i.Description)) Line($" description {i.Description}");
                Line($" ip address {Ipv4.Normalize(i.Address)} {Ipv4.Format(Ipv4.Mask(i.Prefix))}");
                Line(i.Shutdown ? " shutdown" : " no shutdown");
            }

            foreach (var r in d.Routes)
                Line($"ip route {Ipv4.Normalize(r.Network)} {Ipv4.Format(Ipv4.Mask(r.Prefix))} {Ipv4.Normalize(r.NextHop)}");
        }

        return sb.ToString().TrimEnd('\n');
    }
}
