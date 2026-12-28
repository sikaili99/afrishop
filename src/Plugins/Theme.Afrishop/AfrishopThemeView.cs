using Grand.Web.Common.Themes;

namespace Theme.Afrishop;

public class AfrishopThemeView : IThemeView
{
    public string AreaName => "";
    public string ThemeName => "Afrishop";

    public ThemeInfo ThemeInfo => new("Afrishop", "~/Plugins/Theme.Afrishop/Content/theme.jpg",
        "A marketplace for creators selling e-books, courses, templates and other digital products", false);

    public IEnumerable<string> GetViewLocations()
    {
        return new List<string> {
            "/Views/Afrishop/{1}/{0}.cshtml",
            "/Views/Afrishop/Shared/{0}.cshtml",
            "/Views/{1}/{0}.cshtml",
            "/Views/Shared/{0}.cshtml"
        };
    }
}
