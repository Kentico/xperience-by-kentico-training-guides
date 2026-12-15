namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// A value as a salesperson reads it in the CRM record: <c>Label: value</c>. Used for form answers and contact fields.
/// </summary>
/// <param name="Label">The caption a marketer gave the field, not the database column name.</param>
/// <param name="Value">The value, already turned into text.</param>
public record LabelledValue(string Label, string Value);
