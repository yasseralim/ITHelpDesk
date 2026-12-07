using System.Globalization;

namespace IThelp;

/// <summary>
/// Marker class for .NET Localization (Resources/SharedResource.*.resx).
/// Kept in root namespace IThelp so IStringLocalizer&lt;SharedResource&gt; resolves Resources/SharedResource.*.resx.
/// </summary>
public class SharedResource
{
}

public static class CultureHelper
{
    public const string ArabicCulture = "ar-EG";
    public const string EnglishCulture = "en-US";
    public static readonly string[] SupportedCultures = [ArabicCulture, EnglishCulture];

    public static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);
    public static string Direction => IsArabic ? "rtl" : "ltr";
    public static string HtmlLang => IsArabic ? "ar" : "en";
}
