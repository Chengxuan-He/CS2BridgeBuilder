using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

internal static class ProjectionReplay
{
    private static string Source(int lanes) => lanes switch
    {
        2 => "TwoLaneSuspension.svg",
        3 => "ThreeLaneSuspension.svg",
        4 => "FourLaneSuspension.svg",
        5 => "FiveLaneSuspension.svg",
        _ => throw new NotSupportedException()
    };

    internal static HardcodedNumbers Template(int lanes)
    {
        _ = Source(lanes);
        return BridgeIconProfiles.Projection("Suspension")!;
    }

    internal static ProjectedIcon.StructureFactory Frame(HardcodedNumbers source, double width) =>
        new(source, BridgeSvgFactory.ReplayWidth(width));

    internal static Task<string> GenerateAsync(int lanes, Strip[] strips)
    {
        var root = typeof(ProjectionReplay).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "GameDir").Value!;
        var name = Source(lanes);
        var path = Path.Combine(root, "Cities2_Data", "Content", "Game", "UI", "Media", "Game", "Icons", name);
        return BridgeSvgFactory.GenerateAsync("Suspension", name, File.ReadAllBytes(path), strips);
    }
}

internal static partial class BridgeSvgFactory
{
    internal static double ReplayWidth(double width) =>
        new StructureFactory("Suspension", HardcodedNumbers.Load("Types_Suspension_IconProfile1"),
            new[] {new Strip(width, 0, false)}, null, null).Decks[0].IconWidth;
}
