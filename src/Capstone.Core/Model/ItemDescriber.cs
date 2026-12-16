using System.Reflection;
using SharpQuest.Contracts;

namespace Capstone.Core.Model;

//Turns any object into the rows of a details panel, using nothing but its [Show] attributes.
public static class ItemDescriber
{
    /// <summary>
    /// One row per public instance property that carries [Show] (inherited ones too): the attribute's label,
    /// and the value as text (an empty string for null). Rows are sorted by the attribute's Order.
    /// It never names a model class, so it works for a class that did not exist when it was written.
    /// </summary>
    public static IReadOnlyList<DetailRow> Describe(object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var rows = new List<(int Order, DetailRow Row)>();

        foreach (var property in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0)
                continue;   // an indexer has no single value to show

            if (Attribute.GetCustomAttribute(property, typeof(ShowAttribute), inherit: true) is not ShowAttribute show)
                continue;   // not labelled: not shown

            var value = property.GetValue(item)?.ToString() ?? "";
            rows.Add((show.Order, new DetailRow(show.Label, value)));
        }

        // OrderBy is stable: rows with the same Order stay in the order they were found.
        return rows.OrderBy(r => r.Order).Select(r => r.Row).ToList();
    }
}