using Microsoft.AspNetCore.Components;

namespace PiranhaCommerce.Admin.Components;

/// <summary>
/// The icons a menu entry can name in <c>AdminMenuItem.Icon</c>: small outline pictures drawn in the text colour, so they follow the theme.
/// A name that is not here shows a plain dot, so a plugin with its own icon name still gets a tidy entry.
/// </summary>
public static class AdminIcons
{
    private static readonly Dictionary<string, string> Shapes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["home"] = "<path d=\"M3 11l9-8 9 8\"/><path d=\"M5 10v10h5v-6h4v6h5V10\"/>",
        ["box"] = "<path d=\"M12 2.5l8.5 4.5v10L12 21.5 3.5 17V7z\"/><path d=\"M3.5 7L12 11.5 20.5 7\"/><path d=\"M12 11.5v10\"/>",
        ["cart"] = "<path d=\"M3 4h2.2l2.2 11h10.4l2.2-8H6\"/><circle cx=\"9.5\" cy=\"19.5\" r=\"1.3\"/><circle cx=\"17\" cy=\"19.5\" r=\"1.3\"/>",
        ["users"] = "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20c0-3.6 2.9-6 6.5-6s6.5 2.4 6.5 6\"/><circle cx=\"17.5\" cy=\"9\" r=\"2.5\"/><path d=\"M17 14.2c2.7.2 4.5 2 4.5 5.3\"/>",
        ["chart"] = "<path d=\"M4 20V11\"/><path d=\"M10 20V4\"/><path d=\"M16 20v-8\"/><path d=\"M22 20H2\"/>",
        ["mail"] = "<rect x=\"3\" y=\"5\" width=\"18\" height=\"14\" rx=\"2\"/><path d=\"M3 7l9 6 9-6\"/>",
        ["shield"] = "<path d=\"M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z\"/><path d=\"M9 12l2 2 4-4\"/>",
        ["cog"] = "<circle cx=\"12\" cy=\"12\" r=\"3\"/><circle cx=\"12\" cy=\"12\" r=\"7\"/><path d=\"M12 2v3M12 19v3M2 12h3M19 12h3M4.9 4.9L7 7M17 17l2.1 2.1M4.9 19.1L7 17M17 7l2.1-2.1\"/>",
        ["edit"] = "<path d=\"M4 20h4L19 9l-4-4L4 16z\"/><path d=\"M13.5 6.5l4 4\"/>",
        ["trash"] = "<path d=\"M4 7h16\"/><path d=\"M9 7V4h6v3\"/><path d=\"M6 7l1 13h10l1-13\"/><path d=\"M10 11v5M14 11v5\"/>",
        ["remove"] = "<path d=\"M6 6l12 12M18 6L6 18\"/>",
        ["save"] = "<path d=\"M5 4h11l3 3v13H5z\"/><path d=\"M8 4v5h7V4\"/><path d=\"M8 20v-6h8v6\"/>",
        ["clear"] = "<path d=\"M8 19l-5-5L13 4l7 7-8 8z\"/><path d=\"M9 9l6 6\"/><path d=\"M8 19h12\"/>",
        ["ban"] = "<circle cx=\"12\" cy=\"12\" r=\"8\"/><path d=\"M6.5 6.5l11 11\"/>",
        ["key"] = "<circle cx=\"8\" cy=\"15\" r=\"4\"/><path d=\"M11 12l9-9\"/><path d=\"M16 7l3 3\"/>",
        ["clock"] = "<circle cx=\"12\" cy=\"12\" r=\"8\"/><path d=\"M12 7v5l3 2\"/>",
        ["send"] = "<path d=\"M21 3L3 10.5l7 3 3 7z\"/><path d=\"M10 13.5L21 3\"/>",
        ["check"] = "<path d=\"M5 12.5l4.5 4.5L19 7\"/>",
        ["reply"] = "<path d=\"M9 7L4 12l5 5\"/><path d=\"M4 12h10c4 0 6 2 6 6\"/>",
        ["reply-remove"] = "<path d=\"M9 7L4 12l5 5\"/><path d=\"M4 12h8\"/><path d=\"M15 9l6 6M21 9l-6 6\"/>",
        ["star"] = "<path d=\"M12 3.5l2.6 5.4 5.9.8-4.3 4.1 1.1 5.8L12 16.8l-5.3 2.8 1.1-5.8-4.3-4.1 5.9-.8z\"/>",
        ["unlink"] = "<path d=\"M10 14a4 4 0 010-6l2-2a4 4 0 016 6l-1 1\"/><path d=\"M14 10a4 4 0 010 6l-2 2a4 4 0 01-6-6l1-1\"/><path d=\"M4 4l16 16\"/>",
        ["retry"] = "<path d=\"M20 11a8 8 0 10-2 6\"/><path d=\"M20 4v7h-7\"/>",
        ["power"] = "<path d=\"M12 3v9\"/><path d=\"M7 6.5a8 8 0 1010 0\"/>",
        ["sign-out"] = "<path d=\"M10 4H5v16h5\"/><path d=\"M15 8l4 4-4 4\"/><path d=\"M19 12H9\"/>",
        ["plug"] ="<path d=\"M9 3v5\"/><path d=\"M15 3v5\"/><path d=\"M6 8h12v3a6 6 0 01-12 0z\"/><path d=\"M12 17v4\"/>",
    };

    private const string Dot = "<circle cx=\"12\" cy=\"12\" r=\"3\"/>";

    /// <summary>The icon as an inline SVG, 20 px, aria-hidden (the entry's title is its label).</summary>
    public static MarkupString Svg(string? name) => new(
        "<svg class=\"pc-icon\" viewBox=\"0 0 24 24\" width=\"20\" height=\"20\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\" focusable=\"false\">"
        + (name is not null && Shapes.TryGetValue(name, out var shape) ? shape : Dot) + "</svg>");
}
