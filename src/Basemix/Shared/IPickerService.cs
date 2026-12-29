using Basemix.Lib.Owners;
using Basemix.Lib.Rats;

namespace Basemix.Shared;

public record RatPickerRequest(string Title, Sex? Sex = null, bool? IsAssignedToLitter = null, string? SearchTerm = null);

public record OwnerPickerRequest(string Title = "Find an Owner", string? SearchTerm = null);

public interface IPickerService
{
    Task<RatSearchResult?> PickRatAsync(RatPickerRequest request);
    Task<OwnerSearchResult?> PickOwnerAsync(OwnerPickerRequest request);
}
