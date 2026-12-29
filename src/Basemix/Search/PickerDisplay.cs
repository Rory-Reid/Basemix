using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Shared;

namespace Basemix.Search;

/// <summary>
/// Pure display row for the native rat picker. Owns name/sex/date formatting so the picker page
/// binds display text directly and selection still returns the underlying search result.
/// </summary>
public sealed record RatPickerItem
{
    public RatPickerItem(RatSearchResult result)
    {
        this.Result = result;
        this.Name = string.IsNullOrWhiteSpace(result.Name) ? "Unnamed rat" : result.Name!.Trim();
        this.SexText = result.Sex?.ToString();
        this.DateOfBirthText = result.DateOfBirth is { } dob
            ? $"Born {DateDisplay.FormatDate(dob)}"
            : null;
    }

    public RatSearchResult Result { get; }
    public string Name { get; }
    public string? SexText { get; }
    public bool HasSex => !string.IsNullOrEmpty(this.SexText);
    public string? DateOfBirthText { get; }
    public bool HasDateOfBirth => !string.IsNullOrEmpty(this.DateOfBirthText);

    public string AccessibleDescription => string.Join(", ",
        new[] { this.Name, this.SexText, this.DateOfBirthText }.Where(part => !string.IsNullOrWhiteSpace(part)));
}

/// <summary>
/// Pure display row for the native owner picker.
/// </summary>
public sealed record OwnerPickerItem
{
    public OwnerPickerItem(OwnerSearchResult result)
    {
        this.Result = result;
        this.Name = string.IsNullOrWhiteSpace(result.Name) ? "Unnamed owner" : result.Name!.Trim();
    }

    public OwnerSearchResult Result { get; }
    public string Name { get; }
    public string AccessibleDescription => this.Name;
}
