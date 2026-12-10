namespace TrainingGuides.Web.Features.LeadScoring.Shared;

/// <summary>
/// How warm a lead is.
/// </summary>
/// <remarks>
/// The enum name is what gets stored in the contact field, so renaming a member
/// changes stored data. Contact group conditions match on these strings too.
/// </remarks>
public enum LeadTier
{
    Cold,
    Warm,
    Hot
}
