namespace CompiladorRedes.Core;

/// <summary>Árbol sintáctico abstracto (AST) del lenguaje de red.</summary>
public sealed class ProgramNode
{
    public List<DeviceNode> Devices { get; } = new();
}

public sealed class DeviceNode
{
    public string Name { get; set; } = "";
    public int Line { get; set; }
    public List<InterfaceNode> Interfaces { get; } = new();
    public List<RouteNode> Routes { get; } = new();
}

public sealed class InterfaceNode
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public int Prefix { get; set; } = -1;          // -1 = falta o no es numérico
    public string? Description { get; set; }
    public bool Shutdown { get; set; }
    public int Line { get; set; }
}

public sealed class RouteNode
{
    public string Network { get; set; } = "";
    public int Prefix { get; set; } = -1;
    public string NextHop { get; set; } = "";
    public int Line { get; set; }
}
