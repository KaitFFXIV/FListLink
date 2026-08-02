using System.Text.RegularExpressions;

namespace EasySocialMediaPlugin;

public static partial class RefSheetResolver
{
    public static bool TryResolve(string searchComment, out string url, out string displayName)
    {
        url = string.Empty;
        displayName = string.Empty;

        var match = RefStRegex().Match(searchComment);
        if (!match.Success)
        {
            return false;
        }

        var name = match.Groups["name"].Value;
        displayName = name;
        url = "https://ref.st/" + name;
        return true;
    }

    [GeneratedRegex(@"(?i)(?<![a-z0-9.\-/])ref\.st/(?<name>[a-z0-9_\-]{1,64})(?![a-z0-9_\-])")]
    private static partial Regex RefStRegex();
}
