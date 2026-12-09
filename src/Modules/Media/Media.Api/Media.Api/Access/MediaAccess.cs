using Ardalis.Result;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Media.Api.Access;

internal static class MediaAccess
{
    /// <summary>
    /// «Бібліотека фото» on «Права доступу»: photos, folders and every write (passport PDFs too). Manager and Admin until
    /// someone saves other rights.
    /// </summary>
    public const string Policy = "access:media";

    /// <summary>
    /// Reads a passport PDF needs: «Бібліотека фото» or «Паспорти моделей» (CAT-020, 2026-12-09). A photo still needs
    /// <see cref="Policy"/>; the endpoints that may return one check it with <see cref="SeesPhotosAsync"/>.
    /// </summary>
    public const string Read = "access:media|model-passports";

    /// <summary>Hard ceiling for the multipart body; the configured photo limit is checked by the upload validator.</summary>
    public const long MaxRequestBytes = 32L * 1024 * 1024;

    /// <summary>Whether the user may see photos of the library (view on «Бібліотека фото»).</summary>
    public static async Task<bool> SeesPhotosAsync(this IAuthorizationService authorization, ClaimsPrincipal user) =>
        (await authorization.AuthorizeAsync(user, Policy)).Succeeded;
}
