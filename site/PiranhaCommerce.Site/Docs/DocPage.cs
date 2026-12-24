namespace PiranhaCommerce.Site.Docs;

/// <summary>One documentation page, rendered once at startup.</summary>
/// <param name="Slug">Path under the docs root without ".md" ("guides/pricing"); empty for the front page.</param>
public sealed record DocPage(string Slug, string Title, string Section, int Order, string Description, string Html, IReadOnlyList<DocHeading> Headings, string PlainText);
