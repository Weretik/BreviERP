namespace Correspondence.Application.Abstractions;

/// <summary>Staff accounts for mailbox owners; adapter over Identity.</summary>
public interface IMailboxStaff
{
    /// <summary>The full name of an account that is not blocked; null when there is none.</summary>
    Task<string?> FindNameAsync(int userId, CancellationToken cancellationToken);
}
