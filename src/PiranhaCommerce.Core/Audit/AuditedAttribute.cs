namespace PiranhaCommerce.Core.Audit;

/// <summary>Put on an entity class to have every create, change and delete of it recorded in the audit log (when the Audit package is installed).</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AuditedAttribute : Attribute;
