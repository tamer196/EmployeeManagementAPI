namespace EmployeeManagement.Models;

/// <summary>A parsed <c>sort</c> parameter: field names from a fixed list, <c>-</c> for descending.</summary>
public static class SortSpec
{
    /// <summary>Parses the sort text. Returns false (with a message) for a field that is not in <paramref name="allowed"/>.</summary>
    public static bool TryParse(string? sort, string[] allowed, string defaultField, out List<(string Field, bool Descending)> fields, out string? error)
    {
        fields = [];
        error = null;
        if (string.IsNullOrWhiteSpace(sort))
        {
            fields.Add((defaultField, false));
            return true;
        }

        foreach (var part in sort.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var descending = part.StartsWith('-');
            var name = part.TrimStart('-', '+');
            var field = allowed.FirstOrDefault(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
            if (field is null)
            {
                error = $"Cannot sort by '{name}'. Allowed fields: {string.Join(", ", allowed)}.";
                return false;
            }

            if (!fields.Exists(f => f.Field == field))
            {
                fields.Add((field, descending));
            }
        }

        if (fields.Count == 0)
        {
            fields.Add((defaultField, false));
        }

        return true;
    }
}
