namespace PiranhaCommerce.Site.Docs;

public sealed record DocSearchHit(DocPage Page, string? HeadingId, string? HeadingText, string Snippet, int Score);
