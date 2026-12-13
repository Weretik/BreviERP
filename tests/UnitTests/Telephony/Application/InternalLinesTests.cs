using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Telephony.Application.Features.Lines.Commands.CreateInternalLine;
using Telephony.Application.Features.Lines.Commands.DeleteInternalLine;
using Telephony.Application.Features.Lines.Commands.UpdateInternalLine;
using Telephony.Application.Features.Lines.Queries.GetInternalLines;
using Telephony.Application.Features.Lines.Queries.GetTelephonyStaff;
using Telephony.Infrastructure.Persistence.Repositories;
using UnitTests.Telephony.Domain;

namespace UnitTests.Telephony.Application;

/// <summary>«Телефонія Binotel»: internal numbers tied to managers (TEL-001 R-09).</summary>
public sealed class InternalLinesTests
{
    private TelephonyTestHarness _harness = null!;

    [SetUp]
    public void SetUp() => _harness = new TelephonyTestHarness();

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task<Result<CreateInternalLineResponse>> CreateAsync(string number, int staff)
    {
        await using var db = _harness.NewContext();
        return await new CreateInternalLineHandler(new InternalLineRepository(db), _harness.Staff, db, _harness.Time)
            .Handle(new CreateInternalLineCommand(number, staff), CancellationToken.None);
    }

    private async Task<InternalLinesDto> ListAsync()
    {
        await using var db = _harness.NewContext();
        return await new GetInternalLinesHandler(db).Handle(new GetInternalLinesQuery(), CancellationToken.None);
    }

    [Test]
    public async Task A_number_is_tied_to_an_active_staff_member_with_a_name_snapshot()
    {
        var created = await CreateAsync(" 901 ", 7);

        var line = (await ListAsync()).Lines.Single();
        Assert.Multiple(() =>
        {
            Assert.That(created.IsSuccess, Is.True);
            Assert.That(line.Id, Is.EqualTo(created.Value.Id));
            Assert.That(line.Number, Is.EqualTo("901"));
            Assert.That(line.StaffName, Is.EqualTo("Олена Коваль"));
        });
    }

    [Test]
    public async Task A_taken_number_an_unknown_person_or_a_bad_number_is_refused()
    {
        await CreateAsync("901", 7);

        var taken = await CreateAsync("901", 8);
        var unknown = await CreateAsync("902", 99);
        var bad = await CreateAsync("90a", 7);

        Assert.Multiple(() =>
        {
            Assert.That(taken.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(bad.Status, Is.EqualTo(ResultStatus.Invalid));
        });
    }

    [Test]
    public async Task A_line_moves_to_another_person_and_can_be_deleted()
    {
        var id = (await CreateAsync("901", 7)).Value.Id;

        Result updated, deleted, missing;
        await using (var db = _harness.NewContext())
            updated = await new UpdateInternalLineHandler(new InternalLineRepository(db), _harness.Staff, db, _harness.Time)
                .Handle(new UpdateInternalLineCommand(id, 8), CancellationToken.None);
        var afterUpdate = (await ListAsync()).Lines.Single().StaffName;
        await using (var db = _harness.NewContext())
            deleted = await new DeleteInternalLineHandler(new InternalLineRepository(db), db)
                .Handle(new DeleteInternalLineCommand(id), CancellationToken.None);
        await using (var db = _harness.NewContext())
            missing = await new DeleteInternalLineHandler(new InternalLineRepository(db), db)
                .Handle(new DeleteInternalLineCommand(id), CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(updated.IsSuccess, Is.True);
            Assert.That(afterUpdate, Is.EqualTo("Ігор Мельник"));
            Assert.That(deleted.IsSuccess, Is.True);
            Assert.That(missing.Status, Is.EqualTo(ResultStatus.NotFound));
            await using var db = _harness.NewContext();
            Assert.That(await db.InternalLines.CountAsync(), Is.Zero);
        });
    }

    [Test]
    public async Task Numbers_seen_in_calls_without_a_person_are_listed_with_binotels_latest_name()
    {
        await CreateAsync("901", 7);
        await _harness.RecordAsync(CallTests.Facts(id: 1, internalNumber: "901"));
        await _harness.RecordAsync(CallTests.Facts(id: 2, internalNumber: "903", employee: "Старе ім'я",
            start: TelephonyTestHarness.Now.AddDays(-2)));
        await _harness.RecordAsync(CallTests.Facts(id: 3, internalNumber: "903", employee: "Нове ім'я",
            start: TelephonyTestHarness.Now.AddDays(-1)));

        var lines = await ListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(lines.Lines.Single().CallCount, Is.EqualTo(1));
            Assert.That(lines.Unassigned.Single().Number, Is.EqualTo("903"));
            Assert.That(lines.Unassigned.Single().CallCount, Is.EqualTo(2));
            Assert.That(lines.Unassigned.Single().BinotelName, Is.EqualTo("Нове ім'я"));
        });
    }

    [Test]
    public async Task The_staff_list_comes_from_identity() =>
        Assert.That((await new GetTelephonyStaffHandler(_harness.Staff).Handle(new GetTelephonyStaffQuery(),
            CancellationToken.None)).Select(x => x.Name), Is.EqualTo(new[] { "Олена Коваль", "Ігор Мельник" }));
}
