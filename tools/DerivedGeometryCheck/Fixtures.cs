using Game.Prefabs;

// The harness uses the installed Geometry methods, with stand-ins for Unity object
// creation, prefab component cloning and the upstream coordinate transformation.
namespace Game.Prefabs
{
    internal class PrefabBase
    {
        internal string name = "render";
        internal bool ShareProfile;
        internal readonly List<object> components = new();
        internal int ProfileReads;
        internal T? GetComponent<T>() where T : class
        {
            if (typeof(T) == typeof(LodProperties)) ProfileReads++;
            return components.OfType<T>().FirstOrDefault();
        }
        internal bool Has<T>() => components.OfType<T>().Any();
        internal void AddComponentFrom(object component) =>
            components.Add(!ShareProfile && component is LodProperties lods ? lods with { } : component);
    }

    internal sealed record LodProperties(float Bias, float ShadowBias)
    {
        internal RenderPrefab[] m_LodMeshes = Array.Empty<RenderPrefab>();
    }

    internal enum BoneType { Static, Moving }
    internal sealed class ProceduralAnimationProperties
    {
        internal sealed record BoneInfo(BoneType m_Type);
        internal BoneInfo[]? m_Bones { get; set; }
        internal object[]? m_Animations { get; set; }
    }
    internal sealed class BaseProperties { }
    internal sealed class ColorProperties { }
    internal sealed class EmissiveProperties { }

    internal sealed class RenderPrefab : PrefabBase
    {
        internal bool Destroyed;
        internal Exception? Failure;
        public static bool operator ==(RenderPrefab? a, RenderPrefab? b) =>
            ReferenceEquals(a,b) || a is null && b is { Destroyed: true } || b is null && a is { Destroyed: true };
        public static bool operator !=(RenderPrefab? a, RenderPrefab? b) => !(a == b);
        public override bool Equals(object? other) => ReferenceEquals(this, other);
        public override int GetHashCode() => base.GetHashCode();
        internal int vertexCount, indexCount, meshCount, indexCountLODOverride;
        internal float surfaceArea;
        internal bool isImpostor, manualVTRequired;
    }
}

namespace BridgeBuilder.Bridges
{
    internal static class ScriptableObject
    {
        internal static T CreateInstance<T>() where T : new() => new();
    }

    internal static class TowerWidening
    {
        internal sealed class Profile { }
    }

    internal sealed partial class TowerFactory
    {
        private readonly List<(RenderPrefab Source, string Name, float Extra)> _calls = new();
        private readonly TowerWidening.Profile _profile = new();

        private RenderPrefab Widen(RenderPrefab source, RenderPrefab target, string name, float extra,
            TowerWidening.Profile? profile, bool railings, bool preserveGeometry, bool isLod)
        {
            Check(isLod && _calls.Count < 8, "Unexpected recursive LOD derivation");
            Check(profile == _profile && railings && !preserveGeometry, "Lost root profile or railing plan");
            _calls.Add((source, name, extra));
            if (source.Failure != null) throw source.Failure;
            CopyLevelComponents(source, target, name, extra, profile, railings, preserveGeometry, declared: null);
            return target;
        }
    }
}
