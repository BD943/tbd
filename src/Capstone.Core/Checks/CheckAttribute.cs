
namespace Capstone.Core.Checks;
 
/// <summary>
/// Marks a public method as a check, the way xUnit's [Fact] does. A check passes if it returns
/// and fails if it throws. Give Skip a reason and the check is skipped and never runs.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CheckAttribute : Attribute
{
    //Why this check is switched off. Null or empty means it runs.
    public string? Skip { get; set; }
}