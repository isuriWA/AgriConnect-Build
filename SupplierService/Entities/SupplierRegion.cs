namespace SupplierService.Entities;

/// <summary>One district a supplier delivers to. A supplier can have many.</summary>
public class SupplierRegion
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string District { get; set; } = string.Empty;
}
