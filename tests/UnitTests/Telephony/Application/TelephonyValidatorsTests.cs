using Telephony.Application.Features.Calls.Commands.RecordBinotelCall;
using Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;
using Telephony.Application.Features.Calls.Queries.GetCallRecording;
using Telephony.Application.Features.Calls.Queries.GetCustomerCalls;
using Telephony.Application.Features.Lines.Commands.CreateInternalLine;
using UnitTests.Telephony.Domain;

namespace UnitTests.Telephony.Application;

/// <summary>Inputs of «Дзвінки» are checked with Ukrainian messages.</summary>
public sealed class TelephonyValidatorsTests
{
    [Test]
    public void A_webhook_call_needs_an_id_and_a_start()
    {
        var result = new RecordBinotelCallValidator().Validate(new RecordBinotelCallCommand(
            CallTests.Facts(id: 0) with { StartedAt = default }));

        Assert.That(result.Errors.Select(x => x.ErrorMessage), Is.EquivalentTo(new[]
        {
            "Дзвінок Binotel має мати номер generalCallID.", "Дзвінок має мати час початку."
        }));
    }

    [TestCase(0, false)]
    [TestCase(1, true)]
    [TestCase(200, true)]
    [TestCase(201, false)]
    public void A_step_reads_from_1_to_200_windows(int windows, bool valid) =>
        Assert.That(new SyncBinotelCallsValidator().Validate(new SyncBinotelCallsCommand(windows)).IsValid, Is.EqualTo(valid));

    [Test]
    public void A_customer_calls_page_is_checked()
    {
        var result = new GetCustomerCallsValidator().Validate(new GetCustomerCallsQuery(Guid.Empty, (CallKind)9, 0, 101));

        Assert.That(result.Errors.Select(x => x.ErrorMessage), Is.EquivalentTo(new[]
        {
            "Невідомий клієнт.", "Невідомий тип дзвінків.", "Номер сторінки має бути від 1.",
            "На сторінці може бути від 1 до 100 дзвінків."
        }));
    }

    [Test]
    public void A_recording_needs_a_call() =>
        Assert.That(new GetCallRecordingValidator().Validate(new GetCallRecordingQuery(Guid.Empty)).Errors.Single().ErrorMessage,
            Is.EqualTo("Невідомий дзвінок."));

    [Test]
    public void A_line_needs_digits_and_a_person() =>
        Assert.That(new CreateInternalLineValidator().Validate(new CreateInternalLineCommand("90a", 0)).Errors
                .Select(x => x.ErrorMessage),
            Is.EquivalentTo(new[] { "Внутрішній номер — від 1 до 10 цифр.", "Оберіть менеджера." }));
}
