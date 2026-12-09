using System.Text.RegularExpressions;

namespace Forja.Api.Infrastructure;

internal static partial class ArtifactPath
{
    [GeneratedRegex(@"\A(?:[A-Za-z][A-Za-z0-9_]{0,73}\.cs|Generated\.csproj|README\.md|migration\.sql|(?:build|runtime)\.log|Migrations/[A-Za-z0-9_]{1,128}(?:\.Designer)?\.cs)\z", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"\A(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:\.|\z)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeviceName();

    public static string Validate(string name)
    {
        if (!NamePattern().IsMatch(name) || DeviceName().IsMatch(name[(name.LastIndexOf('/') + 1)..]))
            throw new ApiFailure(422, "El nombre del artefacto no pertenece al proyecto generado.");

        return name;
    }
}
