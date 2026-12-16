using Identity.Application.Abstractions;

namespace Identity.Application.Features.Users.Commands.SetStaffCliAccess;

public sealed class SetStaffCliAccessHandler(IStaffAccountService staffAccountService)
    : ICommandHandler<SetStaffCliAccessCommand, Result>
{
    public async ValueTask<Result> Handle(SetStaffCliAccessCommand command, CancellationToken cancellationToken)
        => await staffAccountService.SetCliAccessAsync(command.UserId, command.Allowed, cancellationToken);
}
