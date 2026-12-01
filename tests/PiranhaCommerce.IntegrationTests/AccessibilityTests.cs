namespace PiranhaCommerce.IntegrationTests;

/// <summary>
/// The parts of accessibility that a page's own markup settles and that a change could quietly undo. (Colour contrast, heading order and the rest were checked with
/// axe-core in a real browser; see the sample shop guide.)
/// </summary>
public class AccessibilityTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/shop")]
    [InlineData("/account/sign-in")]
    public async Task Every_shop_page_has_a_skip_link_to_a_main_area_and_a_language(string path)
    {
        var html = await factory.CreateClient().GetStringAsync(path);
        Assert.Contains("href=\"#main\"", html);
        Assert.Contains("<main id=\"main\"", html);
        Assert.Contains("<html lang=\"", html);
    }

    [Fact]
    public async Task The_admin_sign_in_page_has_a_main_area()
    {
        var html = await factory.CreateClient().GetStringAsync("/admin/login");
        Assert.Contains("<main", html);
        Assert.Contains("<html lang=\"", html);
    }

    [Fact]
    public async Task No_admin_table_has_a_column_header_with_nothing_in_it()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src"));
        var offenders = Directory.EnumerateFiles(root, "*.razor", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .Where(f => File.ReadAllText(f).Contains("<th></th>"))
            .Select(f => Path.GetRelativePath(root, f)).ToList();
        Assert.Empty(offenders); // an actions column is named for screen readers: <th><span class="pc-sr-only">Actions</span></th>
        await Task.CompletedTask;
    }
}
