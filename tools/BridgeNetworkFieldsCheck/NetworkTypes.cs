namespace Game.Prefabs
{
    public class NetPrefab : PrefabBase { }
    public partial class NetGeometryPrefab : NetPrefab
    {
        public NetSectionInfo[] m_Sections = [];
        public NetEdgeStateInfo[]? m_EdgeStates;
        public NetNodeStateInfo[]? m_NodeStates;
    }
    public partial class RoadPrefab : NetGeometryPrefab { }
    public partial class TrackPrefab : NetGeometryPrefab { }
    public partial class NetSectionInfo { public NetSectionPrefab m_Section = null!; public bool m_Median; }
    public class NetEdgeStateInfo { public int[]? m_RequireAll; }
    public class NetNodeStateInfo { public int[]? m_RequireAll; }
    public class OverheadNetSections : ComponentBase { public NetSectionInfo[] m_Sections = null!; }
    public class UndergroundNetSections : ComponentBase { public NetSectionInfo[] m_Sections = null!; }
    public class NetSectionPrefab : PrefabBase
    {
        public NetSubSectionInfo[]? m_SubSections;
        public NetPieceInfo[]? m_Pieces;
    }
    public class NetSubSectionInfo { public NetSectionPrefab m_Section = null!; }
    public class NetPieceInfo { public NetPiecePrefab m_Piece = null!; }
    public class NetPiecePrefab : PrefabBase { }
    public class NetLanePrefab : PrefabBase { }
    public class NetLaneGeometryPrefab : NetLanePrefab { public NetLaneMeshInfo[]? m_Meshes; }
    public class NetLaneMeshInfo { public PrefabBase m_Mesh = null!; }
    public class NetLaneInfo { public NetLanePrefab m_Lane = null!; }
    public class NetPieceLanes : ComponentBase { public NetLaneInfo[]? m_Lanes; }
    public class NetPieceCrosswalk : ComponentBase { public NetLanePrefab m_Lane = null!; }
    public class NetPieceObjectInfo { public ObjectPrefab m_Object = null!; }
    public class NetPieceObjects : ComponentBase { public NetPieceObjectInfo[] m_PieceObjects = null!; }
    public class AuxiliaryLaneInfo { public NetLanePrefab m_Lane = null!; }
    public class AuxiliaryLanes : ComponentBase { public AuxiliaryLaneInfo[] m_AuxiliaryLanes = null!; }
    public class SecondaryLaneInfo { public NetLanePrefab m_Lane = null!; }
    public class SecondaryLaneInfo2 { public NetLanePrefab m_Lane = null!; }
    public class SecondaryLane : ComponentBase
    {
        public SecondaryLaneInfo[]? m_LeftLanes, m_RightLanes;
        public SecondaryLaneInfo2[]? m_CrossingLanes;
    }
    public class NetSubObjects : ComponentBase { public NetSubObjectInfo[] m_SubObjects = null!; }
    public partial class NetSubObjectInfo
    {
        public bool m_RequireOutsideConnection, m_RequireElevated;
        public ObjectPrefab m_Object = null!;
    }
    public partial class AuxiliaryNets : ComponentBase { public AuxiliaryNetInfo[] m_AuxiliaryNets = null!; }
    public partial class AuxiliaryNetInfo { public NetPrefab m_Prefab = null!; }
    public partial class ObjectPrefab : PrefabBase { }
    public class ObjectGeometryPrefab : ObjectPrefab { public ObjectMeshInfo[]? m_Meshes; }
    public class ObjectMeshInfo { public PrefabBase? m_Mesh; }
    public class StaticObjectPrefab : ObjectGeometryPrefab { }
    public class ObjectSubObjects : ComponentBase { public ObjectSubObjectInfo[] m_SubObjects = null!; }
    public class ObjectSubObjectInfo { public ObjectPrefab? m_Object; }
    public class Bridge : ComponentBase { public FixedNetSegmentInfo[]? m_FixedSegments; }
    public class FixedNetSegmentInfo { }
}
