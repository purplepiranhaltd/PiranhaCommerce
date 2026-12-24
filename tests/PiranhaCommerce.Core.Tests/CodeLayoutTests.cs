using System.Text.RegularExpressions;

namespace PiranhaCommerce.Core.Tests;

/// <summary>
/// The layout rule that lets a reader find things: each C# file declares one type and is named after it. A part of a partial type
/// is named <c>Type.Part.cs</c>. Nested types stay with the type that owns them.
/// </summary>
public partial class CodeLayoutTests
{
    // A type declared at the left margin, which with file-scoped namespaces means a top-level type.
    [GeneratedRegex(@"^(?:\[[^\]]*\]\s*)?(?:(?:public|internal|file|sealed|static|abstract|partial|readonly|ref|unsafe)\s+)*(?:class|interface|record\s+struct|record\s+class|record|struct|enum|delegate\s+[\w<>\[\]?,.]+)\s+(?<name>[A-Za-z_]\w*)", RegexOptions.Multiline)]
    private static partial Regex TopLevelType();

    [GeneratedRegex(@"^namespace\s+[\w.]+\s*\r?$", RegexOptions.Multiline)]
    private static partial Regex BlockNamespace();

    private static readonly string[] Skipped = ["bin", "obj", "Migrations"];

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "PiranhaCommerce.slnx"))) folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("The solution folder was not found.");
    }

    private static IEnumerable<string> SourceFiles(string root) =>
        new[] { "src", "samples", "site", "tests" }
            .SelectMany(top => Directory.EnumerateFiles(Path.Combine(root, top), "*.cs", SearchOption.AllDirectories))
            .Where(file => !Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar).Any(Skipped.Contains))
            .Where(file => Path.GetFileName(file) != "Program.cs"); // top-level statements

    [Fact]
    public void Each_file_declares_one_type_and_is_named_after_it()
    {
        var root = Root();
        var wrong = new List<string>();
        var checkedFiles = 0;
        foreach (var file in SourceFiles(root))
        {
            var text = File.ReadAllText(file);
            var where = Path.GetRelativePath(root, file);
            checkedFiles++;
            // A namespace with braces would indent its types out of sight of this test.
            if (BlockNamespace().IsMatch(text)) wrong.Add($"{where}: use a file-scoped namespace.");
            var types = TopLevelType().Matches(text).Select(m => m.Groups["name"].Value).Distinct().ToList();
            var name = Path.GetFileNameWithoutExtension(file);
            if (types.Count > 1) wrong.Add($"{where}: declares {string.Join(", ", types)}. Give each its own file.");
            else if (types.Count == 1 && name != types[0] && !name.StartsWith(types[0] + ".", StringComparison.Ordinal)) wrong.Add($"{where}: should be named {types[0]}.cs.");
        }
        Assert.True(checkedFiles > 500, $"Only {checkedFiles} files were looked at.");
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }
}
