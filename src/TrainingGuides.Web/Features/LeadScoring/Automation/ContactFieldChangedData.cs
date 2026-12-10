using CMS.Automation;

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// What the contact-field trigger carries from the event handler to the automation.
/// </summary>
/// <remarks>
/// The list of changed fields is the whole point. Without it the trigger could only
/// ask "is the field equal to this value now", which is true on every later save of
/// the same contact, so the process would start again and again.
/// </remarks>
public class ContactFieldChangedData : IAutomationTriggerData
{
    /// <summary>
    /// Stable identifier for this payload type.
    /// </summary>
    /// <remarks>
    /// Note that this is an instance property. The equivalent on
    /// <see cref="IAutomationProcessData"/> is static. The two interfaces look alike
    /// and differ here, which is easy to get wrong.
    /// </remarks>
    public string Identifier => "TrainingGuides.ContactFieldChangedData";

    /// <summary>
    /// Names of the contact columns that changed in the save that fired this trigger.
    /// </summary>
    public List<string> ChangedFields { get; set; } = [];
}
