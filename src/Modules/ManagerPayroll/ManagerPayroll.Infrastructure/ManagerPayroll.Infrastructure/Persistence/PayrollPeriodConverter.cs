using ManagerPayroll.Domain.Calculation;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ManagerPayroll.Infrastructure.Persistence;

/// <summary>A month is stored as its first day.</summary>
public sealed class PayrollPeriodConverter() : ValueConverter<PayrollPeriod, DateOnly>(x => x.FirstDay, x => PayrollPeriod.Of(x));
