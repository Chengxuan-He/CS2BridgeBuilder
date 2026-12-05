namespace BridgeBuilder.Bridges;
internal static class ClarkStreetMetadata
{
    internal const string NativeName = "ChicagoDrawBridgeRoad";
    internal const string AnchorName = "ChicagoDrawBridge Mesh";
    internal const string Icon = "assetdb://global/37c5b951ed0a1e69eb131ac035964412";
    internal static float RoadWidth => Values.F32[Numeric_Types_ClarkStreet_ClarkStreetMetadata_cs.Values.I32[0]];
    internal static float StructureWidth => Values.F32[Numeric_Types_ClarkStreet_ClarkStreetMetadata_cs.Values.I32[1]];
    private static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_Measurements");
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetMetadata_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetMetadata_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetMetadata_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetMetadata_cs");
}
