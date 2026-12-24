namespace PiranhaCommerce.Ecommerce;

/// <summary>One report as plain rows and columns, for a CSV file or for the admin to show.</summary>
public sealed record ReportTable(string Title, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);
