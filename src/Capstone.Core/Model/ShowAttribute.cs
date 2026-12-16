namespace Capstone.Core.Model;
 
/// <summary>
/// Marks a property a person should see, and says what to call it: [Show("Length")].
/// What the details panel lists is decided by where this attribute is, not by code that names the properties.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ShowAttribute : Attribute
{
    public ShowAttribute(string label)
    {
        Label = label;
    }
 
    //What the value is called when it is shown.
    public string Label { get; }
 
    //Where the row goes: lowest first. Rows with the same Order keep the order reflection found them in.
    public int Order { get; set; }
}