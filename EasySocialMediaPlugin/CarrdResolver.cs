using System.Text.RegularExpressions;

namespace EasySocialMediaPlugin;

public static partial class CarrdResolver
{
    public static bool TryResolve(string searchComment, out string url, out string displayName)
    {
        url = string.Empty;
        displayName = string.Empty;

        var match = CarrdRegex().Match(searchComment);
        if (!match.Success)
        {
            return false;
        }

        var subdomain = match.Groups["sub"].Value;
        displayName = subdomain;
        url = "https://" + subdomain + ".carrd.co";
        return true;
    }

    [GeneratedRegex(@"(?i)(?<![a-z0-9.\-])(?<sub>[a-z0-9](?:[a-z0-9\-]{0,61}[a-z0-9])?)\.(?:carrd(?:\.co)?|crd\.co)(?![a-z0-9.\-])")]
    private static partial Regex CarrdRegex();
}
