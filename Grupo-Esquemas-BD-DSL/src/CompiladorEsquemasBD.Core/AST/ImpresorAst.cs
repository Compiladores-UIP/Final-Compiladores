using System.Text;

namespace CompiladorEsquemasBD.Core.AST;

/// <summary>Convierte el AST en un árbol de texto (├── └──) para consola y documentación.</summary>
public static class ImpresorAst
{
    public static string Imprimir(NodoAst raiz)
    {
        var sb = new StringBuilder();
        sb.AppendLine(raiz.Etiqueta);
        ImprimirHijos(raiz, "", sb);
        return sb.ToString();
    }

    private static void ImprimirHijos(NodoAst nodo, string prefijo, StringBuilder sb)
    {
        var hijos = nodo.Hijos.ToList();
        for (var i = 0; i < hijos.Count; i++)
        {
            var esUltimo = i == hijos.Count - 1;
            sb.Append(prefijo).Append(esUltimo ? "└── " : "├── ").AppendLine(hijos[i].Etiqueta);
            ImprimirHijos(hijos[i], prefijo + (esUltimo ? "    " : "│   "), sb);
        }
    }

    /// <summary>Cuenta los nodos del árbol (para métricas).</summary>
    public static int ContarNodos(NodoAst raiz) => 1 + raiz.Hijos.Sum(ContarNodos);
}
