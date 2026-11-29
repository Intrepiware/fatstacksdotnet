namespace FatStacks.Core.Securities;

public static class SecurityValidation
{
    public static bool ValidQuantity(decimal quantity, byte precision) =>
        precision <= 8 && quantity is > 0 and <= 9999999999.99999999m && decimal.Round(quantity, precision) == quantity;
}
