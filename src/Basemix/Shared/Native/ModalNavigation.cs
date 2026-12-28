namespace Basemix.Shared.Native;

public static class ModalNavigation
{
    public static NavigationPage Create(Page page) =>
        new(page)
        {
            BarBackgroundColor = Color.FromArgb("#0692AA"),
            BarTextColor = Colors.White
        };
}
