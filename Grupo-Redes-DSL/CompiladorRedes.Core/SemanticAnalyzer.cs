namespace CompiladorRedes.Core;

/// <summary>Fase 3: validaciones semánticas sobre el AST. Reporta todos los errores con su línea.</summary>
public static class SemanticAnalyzer
{
    public static List<CompileError> Analyze(ProgramNode program)
    {
        var errors = new List<CompileError>();
        void Err(int line, string message) => errors.Add(new CompileError(CompilePhase.Semantico, line, message));

        var deviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var device in program.Devices)
        {
            if (!NetworkRules.IsValidDeviceName(device.Name))
                Err(device.Line, $"Nombre de dispositivo no válido: “{device.Name}” (debe empezar con letra y usar letras, números, - o _; máximo 40)");
            if (!deviceNames.Add(device.Name))
                Err(device.Line, $"El dispositivo {device.Name} está duplicado");

            var interfaceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var accepted = new List<(InterfaceNode Node, uint Ip)>();
            var addresses = new List<(string Ip, int Prefix)>();

            foreach (var iface in device.Interfaces)
            {
                if (!NetworkRules.IsValidInterfaceName(iface.Name))
                    Err(iface.Line, $"Nombre de interfaz no válido: “{iface.Name}” (ejemplos: G0/0, Gi0/0/1, Fa0/1, Lo0)");
                if (!interfaceNames.Add(iface.Name))
                    Err(iface.Line, $"La interfaz {iface.Name} ya fue definida en {device.Name}");
                if (iface.Description is { Length: > 100 })
                    Err(iface.Line, "La descripción de la interfaz no puede superar 100 caracteres");

                var problem = NetworkRules.ValidateInterfaceAddress(iface.Address, iface.Prefix);
                if (problem is not null) { Err(iface.Line, problem.Message); continue; }

                Ipv4.TryParse(iface.Address, out var ip);
                foreach (var other in accepted)
                {
                    if (NetworkRules.Overlap(ip, iface.Prefix, other.Ip, other.Node.Prefix))
                        Err(iface.Line, $"La subred de {iface.Name} ({iface.Address}/{iface.Prefix}) se solapa con la de {other.Node.Name} ({other.Node.Address}/{other.Node.Prefix})");
                }
                accepted.Add((iface, ip));
                addresses.Add((iface.Address, iface.Prefix));
            }

            var routes = new HashSet<string>();
            foreach (var route in device.Routes)
            {
                var problem = NetworkRules.ValidateRoute(route.Network, route.Prefix, route.NextHop, addresses);
                if (problem is not null) { Err(route.Line, problem.Message); continue; }
                if (!routes.Add($"{route.Network}/{route.Prefix}>{route.NextHop}"))
                    Err(route.Line, $"Ruta duplicada: {route.Network}/{route.Prefix} vía {route.NextHop}");
            }
        }

        return errors.OrderBy(x => x.Line).ToList();
    }
}
