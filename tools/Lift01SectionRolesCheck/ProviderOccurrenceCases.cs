using BridgeBuilder.Bridges;
using Colossal.OdinSerializer;
using Game.Prefabs;

internal static class ProviderOccurrenceCases
{
    private sealed class SectionInfo : NetSectionInfo
    {
        [OdinSerialize] public ObjectPrefab Link { get; set; } = null!;
        public NetSectionPrefab Alias = null!;
    }

    private sealed class PieceInfo : NetPieceInfo
    {
        [OdinSerialize] private ObjectPrefab _link;
        public PieceInfo(ObjectPrefab link) => _link = link;
        public ObjectPrefab Link => _link;
        public NetPiecePrefab Alias = null!;
    }

    internal static void Run(Action<bool> check)
    {
        foreach (bool withObject in new[] { false, true })
        {
            var link = new ObjectPrefab();
            var piece = new NetPiecePrefab { m_Layer = NetPieceLayer.Surface };
            if (withObject) piece.Set(new NetPieceObjects { m_PieceObjects = [new() { m_Object = link }] });
            var info = new PieceInfo(link) { m_Piece = piece, Alias = piece };
            var section = new NetSectionPrefab { m_Pieces = [info] };
            var input = new SectionInfo { m_Section = section, Alias = section, Link = link };
            var edge = new MovableSectionConversion.Branch([], [], [NetPieceRequirements.Node], default, false);
            var node = new MovableSectionConversion.Branch(
                [NetPieceRequirements.Node, NetPieceRequirements.FixedNodeSize], [], [], (NetPieceLayerMask)(-1), false);
            check(MovableSectionConversion.TryConvert("provider", [input], [[edge, node]],
                out var result, out _, out _, out _));
            check(result.Length == 2 && result[0] != result[1]);
            foreach (var entry in result)
            {
                check(entry != input && entry is SectionInfo copy && copy.Link == link && copy.Alias == entry.m_Section);
                check(entry.m_Section.m_Pieces[0] is PieceInfo stored && stored.Link == link && stored.Alias == stored.m_Piece);
            }
            check(result[0].m_Section == section && (result[1].m_Section != section) == withObject);
            check(input.m_Section == section && section.m_Pieces[0] == info && info.m_Piece == piece &&
                piece.Has<NetPieceObjects>() == withObject);
        }
    }
}

// Provider Prefab cloning itself is exercised by OptionalRoadBuilderCheck.
// The native Prefabs in this fixture use their ordinary Clone implementation.
namespace CS2Mods.Shared.Conversion
{
    internal static class PrefabGraphCloner
    {
        internal static PrefabBase? CopyProviderForBranch(PrefabBase source, string name) => null;
    }
}
namespace UnityEngine
{
    public sealed class SerializeField : Attribute { }
    public sealed class SerializeReference : Attribute { }
}
namespace Colossal.OdinSerializer { public sealed class OdinSerializeAttribute : Attribute { } }
