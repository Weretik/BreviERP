using Counterparties.Application.Abstractions.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.SyncKeepinCrmSuppliers;

/// <summary>«Оновити з KeepinCRM» on the admin page.</summary>
public sealed record SyncKeepinCrmSuppliersCommand : ICommand<Result<KeepinCrmSupplierSyncResult>>;
