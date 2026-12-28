namespace Basemix.Shared.Native;

public static class ModalNavigation
{
    public static NavigationPage Create(Page page) =>
        new(page)
        {
            BarBackgroundColor = ThemeHelper.GetColor("ModalBar", ThemeHelper.GetColor("PrimaryDark")),
            BarTextColor = ThemeHelper.GetColor("OnPrimary", Colors.White)
        };
}
