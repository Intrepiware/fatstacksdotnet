namespace FatStacks.Core.Connections;

public static class SchemaCompatibility
{
    public const int ExpectedVersion = 2;
    public static bool IsCompatible(int? version) => version == ExpectedVersion;
}
