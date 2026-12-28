namespace Basemix.Shared;

public interface IUserMessageService
{
    Task ShowSuccessAsync(string message);
    Task ShowErrorAsync(string message);
}
