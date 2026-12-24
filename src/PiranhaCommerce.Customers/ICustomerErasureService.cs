using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Customers;

public interface ICustomerErasureService
{
    /// <summary>
    /// Everything held about the customer, for staff: the record (including staff-only notes), addresses, and each package's part.
    /// Null when the customer does not exist.
    /// </summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<CustomerExportDto?> ExportAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// Erases the customer: record, address book, sign-in and reset links are deleted, and every contributor anonymises its records, in
    /// one transaction. Null when the customer does not exist. Validation error when the confirmation email is wrong; conflict (with the
    /// reasons) when a contributor says it cannot be done yet.
    /// </summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<CustomerErasureResultDto?> EraseAsync(Guid customerId, EraseCustomerInput input, string? actor = null, CancellationToken ct = default);
}
