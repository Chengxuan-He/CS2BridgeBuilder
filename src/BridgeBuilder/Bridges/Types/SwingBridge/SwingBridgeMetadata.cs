namespace BridgeBuilder.Bridges;
// LOD0 source measurement in the native closed frame. StructureWidth includes
// the one-sided maintenance catwalk, but not the below-deck pivot foundation.
internal static class SwingBridgeMetadata
{
    internal const string NativeName = "SwingBridge";
    internal const string AnchorName = "SwingBridgeTest";
    internal const string Icon = "assetdb://global/cc4d3a062fd8715dabf306188aee3d68";
    internal static float RoadWidth => Numeric_Types_SwingBridge_SwingBridgeMetadata_cs.Values.F32[0];
    internal static float StructureWidth => Numeric_Types_SwingBridge_SwingBridgeMetadata_cs.Values.F32[1];
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeMetadata_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeMetadata_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeMetadata_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeMetadata_cs");
}
