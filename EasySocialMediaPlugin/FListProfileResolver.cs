using System.Text.RegularExpressions;
using System;

namespace EasySocialMediaPlugin;

internal static partial class FListProfileResolver
{
    private const string ProfileBaseUrl = "https://f-list.net/c/";

    [GeneratedRegex(
        @"(?ix)(?<![a-z0-9/])(?:https?://(?:www\.)?f-list\.net/)?/?c/(?<name>\p{L}[\p{L}_\-]{0,79})(?![\p{L}\p{N}._~%'\-])",
        RegexOptions.CultureInvariant)]
    private static partial Regex ExplicitProfileRegex();

    [GeneratedRegex(
        @"(?ix)(?<![a-z0-9/])(?:(?:https?://(?:www\.)?f-list\.net/)?/?c/|/c)",
        RegexOptions.CultureInvariant)]
    private static partial Regex MarkerRegex();

    [GeneratedRegex(@"\bask\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AskPrefixRegex();

    public static bool TryResolve(string searchComment, string playerName, out string url) =>
        TryResolve(searchComment, playerName, out url, out _);

    public static bool TryResolve(string searchComment, string playerName, out string url, out string displayName)
    {
        url = string.Empty;
        displayName = string.Empty;
        var normalizedName = playerName.Replace("'", "");

        var explicitMatch = ExplicitProfileRegex().Match(searchComment);
        if (explicitMatch.Success && !PrecededByAsk(searchComment, explicitMatch.Index))
        {
            var explicitName = DecodeOnce(explicitMatch.Groups["name"].Value);
            displayName = explicitName.Length >= 6 ? explicitName : normalizedName;
            url = BuildUrl(displayName);
            return true;
        }

        var markerMatch = MarkerRegex().Match(searchComment);
        if (markerMatch.Success && !PrecededByAsk(searchComment, markerMatch.Index))
        {
            displayName = normalizedName;
            url = BuildUrl(normalizedName);
            return true;
        }

        var embeddedIndex = searchComment.IndexOf("/c/", StringComparison.OrdinalIgnoreCase);
        if (embeddedIndex >= 0 && !PrecededByAsk(searchComment, embeddedIndex))
        {
            displayName = normalizedName;
            url = BuildUrl(normalizedName);
            return true;
        }

        return false;
    }

    private static bool PrecededByAsk(string searchComment, int matchStart) =>
        AskPrefixRegex().IsMatch(searchComment.AsSpan(0, matchStart));

    private static string BuildUrl(string profileName)
    {
        var normalized = Regex.Replace(profileName.Trim(), @"\s+", " ");
        return ProfileBaseUrl + Uri.EscapeDataString(normalized);
    }

    private static string DecodeOnce(string profileName)
    {
        try
        {
            return Uri.UnescapeDataString(profileName);
        }
        catch (UriFormatException)
        {
            return profileName;
        }
    }
}
