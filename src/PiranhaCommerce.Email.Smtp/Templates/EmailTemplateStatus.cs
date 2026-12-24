namespace PiranhaCommerce.Email.Smtp;

public enum EmailTemplateStatus
{
    /// <summary>Using the wording the platform ships with.</summary>
    Default = 0,

    /// <summary>Edited here.</summary>
    Customised = 1,

    /// <summary>A package declared this email but this sender has no wording for it: sending it fails until one is written.</summary>
    NotSetUp = 2,
}
