using System.Text.RegularExpressions;

namespace ArchitectureTests.Layers.Api;

/// <summary>
/// An endpoint sends one command or query (module rules, «Layer responsibilities»): two in a row leave half the work
/// saved when the second fails, so the steps belong together inside one command. Counts what the source sends, a loop
/// as many. Only endpoints and middleware send, so a helper cannot hide a second message.
/// </summary>
public sealed class EndpointSingleMessageTests
{
    private static readonly Regex Send = new(@"\.\s*(Send|Publish|CreateStream)\b(?=\s*[<(,)])");

    private static readonly Regex Repeat =
        new(@"\b(foreach|for|while)\s*\(|\bdo\s*\{|\.\s*(Select|SelectMany|ForEach|ForEachAsync)\s*\(");

    [Test]
    public void Every_endpoint_sends_at_most_one_command_or_query()
    {
        var endpoints = ApiFiles().Where(IsEndpoint).ToArray();
        var offending = endpoints
            .Select(file => (File: file, Lines: SendLines(File.ReadAllText(file))))
            .Where(endpoint => endpoint.Lines.Length > 1)
            .Select(endpoint => $"{Relative(endpoint.File)}: lines {string.Join(", ", endpoint.Lines)}")
            .ToArray();

        Assert.That(endpoints, Is.Not.Empty);
        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void Only_endpoints_and_middleware_send_messages()
    {
        var offending = ApiFiles()
            .Where(file => !IsEndpoint(file) && !file.EndsWith("Middleware.cs", StringComparison.Ordinal))
            .Where(file => SendLines(File.ReadAllText(file)).Length > 0)
            .Select(Relative)
            .ToArray();

        Assert.That(offending, Is.Empty);
    }

    [TestCase("await sender.Send(new CreateOrder());", 1)]
    [TestCase("await sender.Send(new CreateOrder()); await sender.Send(new SendInvoice());", 2)]
    [TestCase("foreach (var id in ids) { await sender.Send(new Ship(id)); }", 2)]
    [TestCase("foreach (var id in ids) await sender.Send(new Ship(id));", 2)]
    [TestCase("await Task.WhenAll(ids.Select(id => sender.Send(new Ship(id)).AsTask()));", 2)]
    [TestCase("foreach (var file in files) { Add(file); } await sender.Send(new Import(files));", 1)]
    [TestCase("await sender.Send(new Import(files.Select(file => file.Name)));", 1)]
    [TestCase("// sender.Send(new Old());\nawait sender.Send(new CreateOrder());", 1)]
    public void Sends_are_counted(string code, int expected) =>
        Assert.That(SendLines(code), Has.Length.EqualTo(expected));

    /// <summary>The line of every message the code sends; a send that repeats is listed twice.</summary>
    private static int[] SendLines(string source)
    {
        var code = Regex.Replace(source, @"^[ \t]*//.*$", string.Empty, RegexOptions.Multiline);
        return Send.Matches(code)
            .SelectMany(send => Enumerable.Repeat(code[..send.Index].Count(c => c == '\n') + 1, Repeats(code, send.Index) ? 2 : 1))
            .ToArray();
    }

    private static bool Repeats(string code, int index) =>
        Repeat.Matches(code).Any(start => start.Index < index && index < End(code, start));

    /// <summary>Where the loop (its block or single statement) or the LINQ call ends.</summary>
    private static int End(string code, Match start)
    {
        var isCall = start.Value[0] == '.';
        var depth = 0;
        for (var i = start.Index + start.Length - 1; i < code.Length; i++)
        {
            if (code[i] is '(' or '{') depth++;
            if (code[i] is ')' or '}') depth--;
            if (depth == 0 && (code[i] is '}' or ';' || (isCall && code[i] == ')')))
                return i;
        }

        return code.Length;
    }

    private static bool IsEndpoint(string file) => file.EndsWith("Endpoint.cs", StringComparison.Ordinal);

    private static IEnumerable<string> ApiFiles() =>
        Directory.GetFiles(Path.Combine(Root(), "src"), "*.Api.csproj", SearchOption.AllDirectories)
            .SelectMany(project => Directory.GetFiles(Path.GetDirectoryName(project)!, "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));

    private static string Relative(string path) => Path.GetRelativePath(Root(), path);

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
