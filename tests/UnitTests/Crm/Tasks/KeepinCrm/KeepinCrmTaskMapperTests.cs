using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Crm.Domain.Tasks.ValueObjects;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>A KeepinCRM task in Brevi's words and its people as Brevi managers (TSK-002 R-02, R-04).</summary>
public sealed class KeepinCrmTaskMapperTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly ManagerTaskPerson Olena = new(new UserId(17), "Олена");

    private static KeepinCrmTask Task(string? title = "Задача", string? comment = null, string? deal = null,
        DateTimeOffset? deadline = null, DateTimeOffset? created = null) =>
        new(9, title, comment, false, deadline, null, created, null, deal, null, null);

    [Test]
    public void The_due_time_is_the_deadline_else_the_creation_else_now()
    {
        Assert.Multiple(() =>
        {
            Assert.That(KeepinCrmTaskMapper.Map(Task(deadline: Now.AddDays(2), created: Now.AddDays(-1)), Olena, Olena, null, Now).DueAt,
                Is.EqualTo(Now.AddDays(2)));
            Assert.That(KeepinCrmTaskMapper.Map(Task(created: Now.AddDays(-1)), Olena, Olena, null, Now).DueAt,
                Is.EqualTo(Now.AddDays(-1)));
            Assert.That(KeepinCrmTaskMapper.Map(Task(), Olena, Olena, null, Now).DueAt, Is.EqualTo(Now));
        });
    }

    [Test]
    public void Long_text_is_cut_to_the_limits_and_the_deal_alone_is_the_description()
    {
        var card = KeepinCrmTaskMapper.Map(Task(title: new string('а', 300), deal: "#725 - Замовлення"), Olena, Olena,
            KeepinCrmTaskLink.Customer(Guid.NewGuid(), new string('б', 300)), Now);

        Assert.Multiple(() =>
        {
            Assert.That(card.Title, Has.Length.EqualTo(200));
            Assert.That(card.CustomerName, Has.Length.EqualTo(200));
            Assert.That(card.Description, Is.EqualTo("Угода: #725 - Замовлення"));
            Assert.That(KeepinCrmTaskMapper.Map(Task(comment: " "), Olena, Olena, null, Now).Description, Is.Null);
            Assert.That(KeepinCrmTaskMapper.Map(Task(comment: new string('в', 5000)), Olena, Olena, null, Now).Description,
                Has.Length.EqualTo(4000));
        });
    }

    [Test]
    public void People_are_matched_by_e_mail_then_by_name_and_a_shared_name_matches_nobody()
    {
        var matcher = new KeepinCrmStaffMatcher([
            new TaskStaffMember(17, "Олена Коваль", "Olena@Brevi.test"),
            new TaskStaffMember(18, "Ігор Петренко", null),
            new TaskStaffMember(19, "Іван Іванов", "ivan1@brevi.test"),
            new TaskStaffMember(20, "іван  іванов", "ivan2@brevi.test"),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(matcher.Find(new KeepinCrmPerson("Хтось інший", " olena@brevi.TEST"))!.UserId, Is.EqualTo(new UserId(17)));
            Assert.That(matcher.Find(new KeepinCrmPerson("ІГОР  петренко", "unknown@mail.test"))!.Name, Is.EqualTo("Ігор Петренко"));
            Assert.That(matcher.Find(new KeepinCrmPerson("Іван Іванов", null)), Is.Null, "two managers share the name");
            Assert.That(matcher.Find(new KeepinCrmPerson("Іван Іванов", "ivan2@brevi.test"))!.UserId, Is.EqualTo(new UserId(20)));
            Assert.That(matcher.Find(null), Is.Null);
            Assert.That(matcher.Find(new KeepinCrmPerson(null, null)), Is.Null);
        });
    }
}
