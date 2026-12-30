using System.Globalization;

public static class Lang
{
    public static bool IsTurkish = IsTr(CultureInfo.CurrentUICulture) || IsTr(CultureInfo.CurrentCulture);

    static bool IsTr(CultureInfo culture)
    {
        return culture.TwoLetterISOLanguageName == "tr";
    }

    public static string T(string turkish, string english)
    {
        return IsTurkish ? turkish : english;
    }
}
