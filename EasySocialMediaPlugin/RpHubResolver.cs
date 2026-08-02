using System.Text.RegularExpressions;

namespace EasySocialMediaPlugin;

public static partial class RpHubResolver
{
    public static bool TryResolve(string searchComment, out string url, out string displayName)
    {
        url = string.Empty;
        displayName = string.Empty;

        var match = RpHubRegex().Match(searchComment);
        if (!match.Success)
        {
            return false;
        }

        var id = match.Groups["id"].Value;
        displayName = id;
        url = "https://rphub.co/ch/" + id;
        return true;
    }

    [GeneratedRegex(@"(?i)(?<![a-z0-9.\-/])rphub\.co/ch/(?<id>\d{1,10})(?![0-9])")]
    private static partial Regex RpHubRegex();
}
