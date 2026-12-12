namespace SupplierService.Constants;

public static class SriLankaDistricts
{
    public static readonly string[] All =
    {
        "Ampara", "Anuradhapura", "Badulla", "Batticaloa", "Colombo", "Galle", "Gampaha", "Hambantota",
        "Jaffna", "Kalutara", "Kandy", "Kegalle", "Kilinochchi", "Kurunegala", "Mannar", "Matale",
        "Matara", "Monaragala", "Mullaitivu", "Nuwara Eliya", "Polonnaruwa", "Puttalam", "Ratnapura",
        "Trincomalee", "Vavuniya"
    };

    public static List<string> Normalize(IEnumerable<string> input)
    {
        var result = new List<string>();
        foreach (var raw in input)
        {
            var match = All.FirstOrDefault(d => d.Equals(raw?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new Services.BadRequestException($"'{raw}' is not a valid district.");
            if (!result.Contains(match)) result.Add(match);
        }
        if (result.Count == 0)
            throw new Services.BadRequestException("Select at least one district.");
        return result;
    }
}
