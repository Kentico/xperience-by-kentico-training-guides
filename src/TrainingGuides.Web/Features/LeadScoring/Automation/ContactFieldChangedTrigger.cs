using CMS.Automation;
using CMS.ContactManagement;
using CMS.Helpers;
using Kentico.Xperience.Admin.Base;
using TrainingGuides.Web.Features.LeadScoring.Automation;
using TrainingGuides.Web.Features.LeadScoring.Shared;

[assembly: RegisterAutomationTrigger<ContactFieldChangedTrigger>(
    identifier: ContactFieldChangedTrigger.IDENTIFIER,
    displayName: "Contact field changed",
    Description = "Starts the process when a chosen field on the contact changes to a chosen value.",
    IconName = Icons.Bell)]

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// Starts an automation when a watched field on the contact changes to a given value.
/// </summary>
/// <remarks>
/// <para>
/// This is the only part of the lead scoring MVP that needs a custom trigger. Scoring
/// a form submission or a newsletter sign-up runs on built-in triggers. Scoring a fact
/// about the contact does not, because nothing built in fires when a contact field
/// changes.
/// </para>
/// <para>
/// The class holds no state of its own. One instance is created and reused for every
/// evaluation of every process using this trigger, so anything remembered in a field
/// here would leak between contacts.
/// </para>
/// </remarks>
public class ContactFieldChangedTrigger(
    OncePerWindow<string> warningGate,
    ILogger<ContactFieldChangedTrigger> logger)
    : AutomationTrigger<ContactFieldChangedData, ContactFieldChangedTriggerProperties>
{
    /// <summary>
    /// Identifier stored with every process that uses this trigger, so it must never
    /// change. Renaming it breaks live processes, and a marketer cannot repair them
    /// in Automation Builder. Ship a new class with a new identifier instead.
    /// </summary>
    public const string IDENTIFIER = "TrainingGuides.ContactFieldChanged";

    /// <summary>
    /// Decides whether this save should start the process.
    /// </summary>
    /// <remarks>
    /// Both halves matter. Asking only "did the field change" would score a contact
    /// whose coffee changed from Espresso to Latte. Asking only "does the field hold
    /// the value" would score the same contact again on every later save, because the
    /// answer stays true. Together they mean: it changed, and it changed to this.
    /// </remarks>
    public override Task<bool> Evaluate(
        AutomationTriggerContext context,
        ContactFieldChangedTriggerProperties properties,
        ContactFieldChangedData triggerData,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(properties.FieldName))
        {
            // Silence here would be indistinguishable from a rule that simply never
            // matches, and the marketer who left the box empty has no other signal.
            // Gated, because Evaluate runs once per firing per process.
            if (warningGate.TryEnter($"{IDENTIFIER}:no-field"))
            {
                logger.LogWarning(
                    "The {Trigger} trigger has no contact field configured, so it can never start a process.",
                    IDENTIFIER);
            }

            return Task.FromResult(false);
        }

        bool fieldChanged = triggerData.ChangedFields
            .Any(field => field.Equals(properties.FieldName, StringComparison.OrdinalIgnoreCase));

        return fieldChanged
            ? HasExpectedValue(context, properties, cancellationToken)
            : Task.FromResult(false);
    }

    private async Task<bool> HasExpectedValue(
        AutomationTriggerContext context,
        ContactFieldChangedTriggerProperties properties,
        CancellationToken cancellationToken)
    {
        ContactInfo contact = await context.GetProcessedObject(cancellationToken);

        if (!contact.ContainsColumn(properties.FieldName))
        {
            // A typo in the field name is the likeliest cause, and it is invisible in
            // Automation Builder: the process looks correct and never starts.
            if (warningGate.TryEnter($"{IDENTIFIER}:missing-field:{properties.FieldName}"))
            {
                logger.LogWarning(
                    "The {Trigger} trigger watches contact field '{FieldName}', which does not exist on the contact. "
                    + "Check the spelling of the column name.",
                    IDENTIFIER,
                    properties.FieldName);
            }

            return false;
        }

        string currentValue = ValidationHelper.GetString(contact.GetValue(properties.FieldName), string.Empty);

        return currentValue.Equals(properties.ExpectedValue, StringComparison.OrdinalIgnoreCase);
    }
}
