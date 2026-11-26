namespace OceanZdrav.Data;

/// <summary>Активная сессия: кто вошёл в систему (или гость).</summary>
internal static class Session
{
    public static Models.Employee? Current { get; private set; }

    /// <summary>Гость — просмотр витрины без авторизации.</summary>
    public static bool IsGuest => Current is null;

    public static void SignIn(Models.Employee employee) => Current = employee;

    public static void SignInAsGuest() => Current = null;

    public static void SignOut() => Current = null;
}
