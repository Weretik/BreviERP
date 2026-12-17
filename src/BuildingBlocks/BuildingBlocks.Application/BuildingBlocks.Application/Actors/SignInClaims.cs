namespace BuildingBlocks.Application.Actors;

/// <summary>
/// Claims every sign-in scheme agrees on, so the shared <see cref="ICurrentActor"/> can tell how a person signed in
/// without knowing Identity (ADR-0026).
/// </summary>
public static class SignInClaims
{
    /// <summary>How the person signed in; a cookie session has no such claim.</summary>
    public const string AuthMethod = "auth_method";

    /// <summary>The value of <see cref="AuthMethod"/> for a personal access token (the admin CLI).</summary>
    public const string AuthMethodToken = "token";
}
