namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// One attribute the CRM's duplicate detection matches on, for example the e-mail address.
/// </summary>
/// <param name="Attribute">Dataverse logical name of the attribute, one of the <see cref="DynamicsSchema"/> values.</param>
/// <param name="Value">The value to match. Personal data, so never logged.</param>
public record CrmMatchKey(string Attribute, string Value);
