using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>Repository rules: one type per C# file, and no file longer than 400 physical lines.</summary>
public sealed partial class CodeOrganizationTests
{
    private const int MaxLines = 400;

    [GeneratedRegex(@"^\s*(?:(?:public|internal|private|protected|file|static|sealed|abstract|partial|readonly)\s+)*(?:class|record|struct|interface|enum)\s+\w+",
        RegexOptions.Multiline)]
    private static partial Regex TypeDeclaration();

    public static TheoryData<string> SourceFiles()
    {
        var data = new TheoryData<string>();
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/bin/") || relative.Contains("/obj/")) continue;
            data.Add(relative);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(SourceFiles))]
    public void File_holds_one_type_within_the_line_limit(string relative)
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
        var text = File.ReadAllText(Path.Combine(root, relative));
        Assert.True(text.Split('\n').Length <= MaxLines, $"{relative} exceeds {MaxLines} lines.");
        Assert.True(TypeDeclaration().Matches(text).Count <= 1, $"{relative} declares more than one type.");
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
