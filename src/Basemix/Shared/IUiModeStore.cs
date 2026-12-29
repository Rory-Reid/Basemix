namespace Basemix.Shared;

public enum UiMode
{
    Classic,
    Native
}

public interface IUiModeStore
{
    UiMode Get();
    void Set(UiMode mode);
}
