namespace Basemix.Shared;

public interface INavigator
{
    Task NavigateToAsync(string uri);
    Task BackAsync();
}
