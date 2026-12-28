namespace Basemix.Shared;

public interface INavigator
{
    void NavigateTo(string uri);
    void Back();
}
