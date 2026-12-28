namespace Liber.Domain.Users;

public static class Languages
{
    public const string Azerbaijani = "az";
    public const string English = "en";
    public const string Default = Azerbaijani;

    public static bool IsSupported(string? code) => code is Azerbaijani or English;
}
