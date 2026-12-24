namespace PiranhaCommerce.Core.Audit;

/// <summary>Put on a property that holds personal or secret data: the audit log records that it changed, never its value.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditMaskAttribute : Attribute;
