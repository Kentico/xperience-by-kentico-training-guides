using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace TrainingGuides.Admin.Automation.CrmSync;

internal sealed record CrmOption(string Value, string Label, int Code);

internal static class CrmOptionSets
{
    public static readonly IReadOnlyList<CrmOption> LeadSources = Array.AsReadOnly<CrmOption>(
    [
        new(SyncContactToDynamicsActionProperties.LEAD_SOURCE_WEB, "Web", 8),
        new("advertisement", "Advertisement", 1),
        new("employee-referral", "Employee referral", 2),
        new("external-referral", "External referral", 3),
        new("partner", "Partner", 4),
        new("public-relations", "Public relations", 5),
        new("seminar", "Seminar", 6),
        new("trade-show", "Trade show", 7),
        new("word-of-mouth", "Word of mouth", 9),
        new("other", "Other", 10),
    ]);

    public static readonly IReadOnlyList<CrmOption> Ratings = Array.AsReadOnly<CrmOption>(
    [
        new("hot", "Hot", 1),
        new(SyncContactToDynamicsActionProperties.RATING_WARM, "Warm", 2),
        new("cold", "Cold", 3),
    ]);

    public static int GetCode(IReadOnlyList<CrmOption> options, string? value, string propertyName) =>
        options.FirstOrDefault(option => option.Value == value)?.Code
        ?? throw new InvalidOperationException($"Unknown {propertyName} option: '{value ?? "(null)"}'.");

    public static IEnumerable<DropDownOptionItem> ToDropDownItems(IReadOnlyList<CrmOption> options) =>
        options.Select(option => new DropDownOptionItem { Value = option.Value, Text = option.Label });
}

public class CrmLeadSourceOptionsProvider : IDropDownOptionsProvider
{
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        Task.FromResult(CrmOptionSets.ToDropDownItems(CrmOptionSets.LeadSources));
}

public class CrmRatingOptionsProvider : IDropDownOptionsProvider
{
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems() =>
        Task.FromResult(CrmOptionSets.ToDropDownItems(CrmOptionSets.Ratings));
}
