namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record RendererRequirement(string FileName, string RequiredVersion)
{
    public static bool IsValidFileName(string name)
    {
        if (name.Length is < 4 or > 191 || !char.IsAsciiLetterOrDigit(name[0]) ||
            !name.EndsWith(".js", StringComparison.OrdinalIgnoreCase) || name.Contains("..", StringComparison.Ordinal) ||
            !name.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')) return false;
        var components = name.ToLowerInvariant().Split('.');
        if (components.Any(component => component is "asp" or "aspx" or "cgi" or "phtml" or "phar" or "php" or "php3" or "php4" or "php5" or "php7" or "php8" or "pl" or "py" or "shtml")) return false;
        var stem = components[0];
        return stem is not ("con" or "prn" or "aux" or "nul") &&
            !(stem.Length == 4 && (stem.StartsWith("com", StringComparison.Ordinal) || stem.StartsWith("lpt", StringComparison.Ordinal)) && char.IsAsciiDigit(stem[3]));
    }

    public static bool IsValidVersion(string version) => version.Length is > 0 and <= 191 && char.IsAsciiLetterOrDigit(version[0]) &&
        !version.Contains("..", StringComparison.Ordinal) && version.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '+' or '_');
}
