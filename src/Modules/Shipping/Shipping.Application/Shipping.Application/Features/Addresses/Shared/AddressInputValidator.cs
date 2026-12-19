namespace Shipping.Application.Features.Addresses.Shared;

/// <summary>The shape of <see cref="AddressInput"/>; the domain checks the rest with the same Ukrainian messages.</summary>
public sealed class AddressInputValidator : AbstractValidator<AddressInput>
{
    public AddressInputValidator()
    {
        RuleFor(x => x.Kind).Must(x => AddressKinds.Parse(x) != 0)
            .WithMessage("Оберіть: відділення, поштомат або кур'єр.");
        RuleFor(x => x.City).NotEmpty().WithMessage("Вкажіть місто.")
            .MaximumLength(AddressContent.CityMaxLength).WithMessage($"Місто — до {AddressContent.CityMaxLength} символів.");
        RuleFor(x => x.Point).NotEmpty().WithMessage("Вкажіть номер відділення або адресу.")
            .MaximumLength(AddressContent.PointMaxLength)
            .WithMessage($"Номер відділення або адреса — до {AddressContent.PointMaxLength} символів.");
        RuleFor(x => x.RecipientName).NotEmpty().WithMessage("Вкажіть отримувача.")
            .MaximumLength(AddressContent.RecipientMaxLength)
            .WithMessage($"Отримувач — до {AddressContent.RecipientMaxLength} символів.");
        RuleFor(x => x.RecipientPhone).NotEmpty().WithMessage("Вкажіть телефон отримувача.");
        RuleFor(x => x.Label).MaximumLength(AddressContent.LabelMaxLength)
            .WithMessage($"Назва адреси — до {AddressContent.LabelMaxLength} символів.");
        RuleFor(x => x.Comment).MaximumLength(AddressContent.CommentMaxLength)
            .WithMessage($"Коментар — до {AddressContent.CommentMaxLength} символів.");
    }
}
