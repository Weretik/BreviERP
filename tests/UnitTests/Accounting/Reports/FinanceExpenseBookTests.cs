using Accounting.Application.Features.Accounts.Queries.GetFinanceAccounts;
using Accounting.Application.Features.Categories.Queries.GetFinanceCategories;
using Accounting.Application.Features.Payments.Queries.GetFinanceExpensesByRequests;
using Accounting.Application.Features.Transactions.Commands.CreateFinanceTransaction;
using Accounting.Application.Features.Transactions.Commands.VoidFinanceTransaction;
using Accounting.Contracts.Expenses;
using Accounting.Domain.Categories;
using Accounting.Domain.Movements;
using Accounting.Infrastructure.Contracts.Expenses;
using Mediator;
using static UnitTests.Accounting.FinanceMovementFixture;

namespace UnitTests.Accounting.Reports;

/// <summary>Expenses other modules write through <see cref="IFinanceExpenseBook"/> (MPAY-001 R-09, R-10).</summary>
public sealed class FinanceExpenseBookTests
{
    [Test]
    public async Task Only_active_uah_accounts_and_expense_categories_are_offered()
    {
        using var harness = new AccountingTestHarness();
        var bank = await Account(harness);
        await Account(harness, "Долари", currency: "USD");
        var staff = await Category(harness, "Персонал");
        var salary = await Category(harness, "Зарплата", parentId: staff.Id);
        await Category(harness, "Продажі", CategoryDirection.Income);

        var choices = await Book(harness).GetChoicesAsync(default);

        Assert.Multiple(() =>
        {
            Assert.That(choices.Accounts.Select(x => x.Id), Is.EqualTo(new[] { bank.Id }));
            Assert.That(choices.Categories.Select(x => (x.Id, x.ParentName)),
                Is.EquivalentTo(new[] { (staff.Id, (string?)null), (salary.Id, "Персонал") }));
            Assert.That(choices.EarliestDate, Is.EqualTo(new DateOnly(2026, 10, 1)));
        });
    }

    [Test]
    public async Task A_request_writes_one_expense_and_cancelling_voids_it()
    {
        using var harness = new AccountingTestHarness();
        var expense = await Request(harness);
        var book = Book(harness);

        var first = await book.RecordAsync(expense, default);
        var repeat = await book.RecordAsync(expense, default);
        var saved = (await book.FindAsync([expense.RequestId, Guid.NewGuid()], default)).Single();
        var cancel = await book.CancelAsync(expense.RequestId, expense.By, default);
        var again = await book.CancelAsync(expense.RequestId, expense.By, default);
        var unknown = await book.CancelAsync(Guid.NewGuid(), expense.By, default);

        await using var db = harness.Fresh();
        var row = db.Transactions.Single();
        Assert.Multiple(() =>
        {
            Assert.That(new[] { first, repeat, cancel, again, unknown }, Is.All.Null);
            Assert.That(saved.IsActive, Is.True);
            Assert.That(row.Status, Is.Not.EqualTo(MovementStatus.Active));
        });
    }

    [Test]
    public async Task A_refused_expense_says_why()
    {
        using var harness = new AccountingTestHarness();
        var expense = await Request(harness);
        Assert.That(await Book(harness).RecordAsync(expense with { CategoryId = Guid.NewGuid() }, default), Is.Not.Empty);
    }

    private static async Task<FinanceExpenseRequest> Request(AccountingTestHarness harness) => new(Guid.NewGuid(), Current,
        (await Account(harness)).Id, (await Category(harness, "Зарплата")).Id, 5_600_00, "Настя",
        "Зарплата менеджера за 11.2026", AccountingTestHarness.Director);

    private static FinanceExpenseBook Book(AccountingTestHarness harness) => new(new HandlerSender(harness));

    /// <summary>Sends the book's messages to the module's real handlers.</summary>
    private sealed class HandlerSender(AccountingTestHarness harness) : ISender
    {
        public async ValueTask<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default) =>
            (TResponse)(object)(query switch
            {
                GetFinanceAccountsQuery q => await new GetFinanceAccountsHandler(harness.Fresh()).Handle(q, cancellationToken),
                GetFinanceCategoriesQuery q => await new GetFinanceCategoriesHandler(harness.Fresh()).Handle(q, cancellationToken),
                GetFinanceExpensesByRequestsQuery q => await new GetFinanceExpensesByRequestsHandler(harness.Fresh())
                    .Handle(q, cancellationToken),
                _ => throw new NotSupportedException(query.GetType().Name)
            });

        public async ValueTask<TResponse> Send<TResponse>(ICommand<TResponse> command,
            CancellationToken cancellationToken = default) =>
            (TResponse)(object)(command switch
            {
                CreateFinanceTransactionCommand c => await new CreateFinanceTransactionHandler(harness.Fresh(), harness.Parties,
                    harness.Parties, harness.Time).Handle(c, cancellationToken),
                VoidFinanceTransactionCommand c => await new VoidFinanceTransactionHandler(harness.Fresh(), harness.Parties,
                    harness.Parties, harness.Time).Handle(c, cancellationToken),
                _ => throw new NotSupportedException(command.GetType().Name)
            });

        public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public ValueTask<object?> Send(object message, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamQuery<TResponse> query,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamCommand<TResponse> command,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object message, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
