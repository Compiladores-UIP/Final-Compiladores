namespace CompiladorRedes.Core;

/// <summary>Utilidades de direcciones IPv4 (sin depender de System.Net).</summary>
public static class Ipv4
{
    public static bool TryParse(string? text, out uint value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split('.');
        if (parts.Length != 4) return false;

        uint acc = 0;
        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Length > 3 || !part.All(char.IsAsciiDigit)) return false;
            int n = int.Parse(part);
            if (n > 255) return false;
            acc = (acc << 8) | (uint)n;
        }
        value = acc;
        return true;
    }

    public static string Format(uint v) => $"{v >> 24}.{(v >> 16) & 255}.{(v >> 8) & 255}.{v & 255}";

    public static string Normalize(string text) => TryParse(text, out var v) ? Format(v) : text;

    public static uint Mask(int prefix) => prefix <= 0 ? 0u : uint.MaxValue << (32 - prefix);

    public static uint Network(uint ip, int prefix) => ip & Mask(prefix);

    public static uint Broadcast(uint ip, int prefix) => Network(ip, prefix) | ~Mask(prefix);
}
