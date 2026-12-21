namespace PharmaCare.API.Services;

/// <summary>Single place to switch the whole module between local time and UTC.</summary>
public static class AppClock
{
    public static DateTime Now => DateTime.UtcNow;
}
