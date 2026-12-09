namespace BuildingBlocks.Application.KeepinCrm;

/// <summary>The answer of a KeepinCRM import or sync started while another one holds <see cref="IKeepinCrmReadLock"/>.</summary>
public static class KeepinCrmReadRun
{
    public const string AlreadyRunning =
        "Інший обмін з KeepinCRM (угоди, завдання, клієнти, постачальники або ліди) уже виконується. Спробуйте за кілька хвилин.";
}
