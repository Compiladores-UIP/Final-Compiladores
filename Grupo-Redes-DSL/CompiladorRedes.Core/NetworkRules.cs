using System.Text.RegularExpressions;

namespace CompiladorRedes.Core;

public sealed record RuleError(string Field, string Message);

/// <summary>
/// Reglas de dominio de red. Las usan tanto el analizador semántico del compilador
/// como los formularios CRUD de la web, para que ambos validen exactamente igual.
/// </summary>
public static class NetworkRules
{
    private static readonly Regex DeviceNameRx = new(@"^[A-Za-z][A-Za-z0-9_-]{0,39}\z", RegexOptions.Compiled);
    private static readonly Regex InterfaceNameRx = new(@"^[A-Za-z]+[0-9]+(/[0-9]+)*\z", RegexOptions.Compiled);

    public static bool IsValidDeviceName(string? name) => name is not null && DeviceNameRx.IsMatch(name);

    public static bool IsValidInterfaceName(string? name) =>
        name is not null && name.Length <= 30 && InterfaceNameRx.IsMatch(name);

    public static bool Overlap(uint a, int prefixA, uint b, int prefixB)
    {
        int p = Math.Min(prefixA, prefixB);
        return Ipv4.Network(a, p) == Ipv4.Network(b, p);
    }

    public static RuleError? ValidateInterfaceAddress(string? ip, int prefix)
    {
        if (!Ipv4.TryParse(ip, out var value))
            return new RuleError("IpAddress", $"“{ip}” no es una dirección IPv4 válida (cuatro números de 0 a 255 separados por puntos)");
        if (prefix < 0)
            return new RuleError("PrefixLength", "Falta el prefijo o no es numérico (por ejemplo /24)");
        if (prefix < 1 || prefix > 32)
            return new RuleError("PrefixLength", $"El prefijo /{prefix} no es válido (use de /1 a /32)");

        if (prefix <= 30)
        {
            if (value == Ipv4.Network(value, prefix))
                return new RuleError("IpAddress", $"{ip}/{prefix} es la dirección de red de la subred: no puede asignarse a una interfaz");
            if (value == Ipv4.Broadcast(value, prefix))
                return new RuleError("IpAddress", $"{ip}/{prefix} es la dirección de broadcast de la subred: no puede asignarse a una interfaz");
        }
        return null;
    }

    public static RuleError? ValidateRoute(string? network, int prefix, string? nextHop,
        IEnumerable<(string Ip, int Prefix)> interfaces)
    {
        if (!Ipv4.TryParse(network, out var net))
            return new RuleError("Network", $"La red destino “{network}” no es una dirección IPv4 válida");
        if (prefix < 0)
            return new RuleError("PrefixLength", "Falta el prefijo de la red destino o no es numérico (por ejemplo /24)");
        if (prefix > 32)
            return new RuleError("PrefixLength", $"El prefijo /{prefix} no es válido (use de /0 a /32)");
        if (Ipv4.Network(net, prefix) != net)
            return new RuleError("Network",
                $"{network}/{prefix} no es una dirección de red (debería ser {Ipv4.Format(Ipv4.Network(net, prefix))}/{prefix})");

        if (!Ipv4.TryParse(nextHop, out var gw))
            return new RuleError("NextHop", $"El gateway “{nextHop}” no es una dirección IPv4 válida");

        var list = interfaces.ToList();

        if (list.Any(i => Ipv4.TryParse(i.Ip, out var v) && v == gw))
            return new RuleError("NextHop", $"El gateway {nextHop} coincide con la IP de una interfaz del propio dispositivo");

        var match = list.FirstOrDefault(i =>
            i.Prefix >= 1 && i.Prefix <= 32 &&
            Ipv4.TryParse(i.Ip, out var v) &&
            Ipv4.Network(v, i.Prefix) == Ipv4.Network(gw, i.Prefix));

        if (match.Ip is null)
            return new RuleError("NextHop",
                $"El gateway {nextHop} no es alcanzable: no pertenece a la subred de ninguna interfaz del dispositivo");

        if (match.Prefix <= 30 &&
            (gw == Ipv4.Network(gw, match.Prefix) || gw == Ipv4.Broadcast(gw, match.Prefix)))
            return new RuleError("NextHop", $"El gateway {nextHop} es la dirección de red o de broadcast de su subred");

        return null;
    }
}
