using Kentico.Xperience.Admin.Base.FormAnnotations;

using Microsoft.Extensions.Options;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Offers the sales teams a record can be routed to, read from <c>TrainingGuides:CrmSyncAutomation:OwningTeams</c>.
/// </summary>
/// <remarks>
/// The team names belong to the Dataverse environment, not to the journey, so they are configured rather
/// than typed into every step - a marketer picks from a list that is right for the environment they are in,
/// and a sandbox with different teams needs no code change.
/// </remarks>
public class DynamicsOwningTeamOptionsProvider(IOptions<CrmSyncAutomationOptions> options) : IDropDownOptionsProvider
{
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems()
    {
        var items = new List<DropDownOptionItem>
        {
            new()
            {
                Value = SyncContactToDynamicsActionProperties.OWNING_TEAM_ROUTING_RULES,
                Text = "Let Dynamics routing rules decide",
            },
        };

        items.AddRange(options.Value.OwningTeams
            .Where(team => !string.IsNullOrWhiteSpace(team))
            .Select(team => new DropDownOptionItem { Value = team, Text = team }));

        return Task.FromResult<IEnumerable<DropDownOptionItem>>(items);
    }
}
