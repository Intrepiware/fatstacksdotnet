namespace FatStacks.Desktop;

internal static class ReconciliationStatusFormatter
{
    public static string GetName(byte status) => status switch
    {
        1 => "Reconciling",
        2 => "Cleared",
        _ => "Uncleared"
    };
}
