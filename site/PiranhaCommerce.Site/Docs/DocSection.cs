namespace PiranhaCommerce.Site.Docs;

public sealed record DocSection(string Folder, string Title, IReadOnlyList<DocPage> Pages);
