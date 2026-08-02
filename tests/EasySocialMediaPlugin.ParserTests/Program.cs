using EasySocialMediaPlugin;

var cases = new[]
{
    new TestCase("/c/", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("RP profile: /c", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("visit c/Foo", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("visit /c/Foo", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("visit c/Foo_Bar", "Jane Doe", true, "https://f-list.net/c/Foo_Bar"),
    new TestCase("visit /c/Foo-Bar", "Jane Doe", true, "https://f-list.net/c/Foo-Bar"),
    new TestCase("https://f-list.net/c/Foo%20Bar", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("c/Foo123", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("c/♥", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("c/", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("/c/ RP-friendly", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("No profile marker here", "Jane Doe", false, string.Empty),
    new TestCase("abc/c/not-a-marker", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("flist/c/", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("ask abc/c/", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("ask /c/", "Jane Doe", false, string.Empty),
    new TestCase("ask /c", "Jane Doe", false, string.Empty),
    new TestCase("ask c/", "Jane Doe", false, string.Empty),
    new TestCase("ASK /c/", "Jane Doe", false, string.Empty),
    new TestCase("ask/c/", "Jane Doe", false, string.Empty),
    new TestCase("please ask /c/", "Jane Doe", false, string.Empty),
    new TestCase("task /c/", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("ask me /c/", "Jane Doe", true, "https://f-list.net/c/Jane%20Doe"),
    new TestCase("/c/", "B'eta Hera", true, "https://f-list.net/c/Beta%20Hera"),
    new TestCase("RP profile: /c", "N'arita Tia", true, "https://f-list.net/c/Narita%20Tia"),
};

var failures = 0;
foreach (var test in cases)
{
    var resolved = FListProfileResolver.TryResolve(test.SearchComment, test.PlayerName, out var url);
    if (resolved == test.ExpectedResolved && url == test.ExpectedUrl)
    {
        Console.WriteLine($"PASS: {test.SearchComment}");
        continue;
    }

    failures++;
    Console.Error.WriteLine(
        $"FAIL: {test.SearchComment} => resolved={resolved}, url={url}; expected resolved={test.ExpectedResolved}, url={test.ExpectedUrl}");
}

var carrdCases = new[]
{
    new CarrdTestCase("vortis.carrd.co", true, "https://vortis.carrd.co", "vortis"),
    new CarrdTestCase("check out my-profile.carrd.co for info", true, "https://my-profile.carrd.co", "my-profile"),
    new CarrdTestCase("no carrd here", false, string.Empty, string.Empty),
    new CarrdTestCase("notcarrd.co", false, string.Empty, string.Empty),
    new CarrdTestCase("xvortis.carrd.co", true, "https://xvortis.carrd.co", "xvortis"),
    new CarrdTestCase("beaxiv.carrd", true, "https://beaxiv.carrd.co", "beaxiv"),
    new CarrdTestCase("beaxiv.crd.co", true, "https://beaxiv.carrd.co", "beaxiv"),
};

foreach (var test in carrdCases)
{
    var resolved = CarrdResolver.TryResolve(test.SearchComment, out var url, out var name);
    if (resolved == test.ExpectedResolved && url == test.ExpectedUrl && name == test.ExpectedName)
    {
        Console.WriteLine($"PASS: [carrd] {test.SearchComment}");
        continue;
    }

    failures++;
    Console.Error.WriteLine(
        $"FAIL: [carrd] {test.SearchComment} => resolved={resolved}, url={url}, name={name}; expected resolved={test.ExpectedResolved}, url={test.ExpectedUrl}, name={test.ExpectedName}");
}

var refCases = new[]
{
    new CarrdTestCase("ref.st/vortis", true, "https://ref.st/vortis", "vortis"),
    new CarrdTestCase("my ref: ref.st/my-char_2", true, "https://ref.st/my-char_2", "my-char_2"),
    new CarrdTestCase("no ref here", false, string.Empty, string.Empty),
    new CarrdTestCase("xref.st/nope", false, string.Empty, string.Empty),
};

foreach (var test in refCases)
{
    var resolved = RefSheetResolver.TryResolve(test.SearchComment, out var url, out var name);
    if (resolved == test.ExpectedResolved && url == test.ExpectedUrl && name == test.ExpectedName)
    {
        Console.WriteLine($"PASS: [ref] {test.SearchComment}");
        continue;
    }

    failures++;
    Console.Error.WriteLine(
        $"FAIL: [ref] {test.SearchComment} => resolved={resolved}, url={url}, name={name}; expected resolved={test.ExpectedResolved}, url={test.ExpectedUrl}, name={test.ExpectedName}");
}

var rpHubCases = new[]
{
    new CarrdTestCase("rphub.co/ch/12345", true, "https://rphub.co/ch/12345", "12345"),
    new CarrdTestCase("check rphub.co/ch/99 for my profile", true, "https://rphub.co/ch/99", "99"),
    new CarrdTestCase("no rphub here", false, string.Empty, string.Empty),
    new CarrdTestCase("xrphub.co/ch/1", false, string.Empty, string.Empty),
};

foreach (var test in rpHubCases)
{
    var resolved = RpHubResolver.TryResolve(test.SearchComment, out var url, out var name);
    if (resolved == test.ExpectedResolved && url == test.ExpectedUrl && name == test.ExpectedName)
    {
        Console.WriteLine($"PASS: [rphub] {test.SearchComment}");
        continue;
    }

    failures++;
    Console.Error.WriteLine(
        $"FAIL: [rphub] {test.SearchComment} => resolved={resolved}, url={url}, name={name}; expected resolved={test.ExpectedResolved}, url={test.ExpectedUrl}, name={test.ExpectedName}");
}

return failures == 0 ? 0 : 1;

internal sealed record TestCase(
    string SearchComment,
    string PlayerName,
    bool ExpectedResolved,
    string ExpectedUrl);

internal sealed record CarrdTestCase(
    string SearchComment,
    bool ExpectedResolved,
    string ExpectedUrl,
    string ExpectedName);
