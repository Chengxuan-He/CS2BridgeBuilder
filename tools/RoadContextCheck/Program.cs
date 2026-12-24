using System;
using System.Collections.Generic;
using BridgeBuilder.Bridges;
using BridgeBuilder.Systems;
using Game.Prefabs;
using Game.Net;
using Unity.Entities;
static class Check {
 static void Need(bool x,string m){if(!x)throw new Exception(m);}
 static void Main(){
  SelectionCases.Run();
  var orientation=GeometryFlags.InvertCompositionHandedness|GeometryFlags.FlipCompositionHandedness;
  Need(BridgeRoadContext.CompositionHandedness(orientation,true).m_General==(CompositionFlags.General.Invert|CompositionFlags.General.Flip),"left-hand traffic lost inversion");
  Need(BridgeRoadContext.CompositionHandedness(orientation|GeometryFlags.IsLefthanded,true)==default,"same-handed source inverted");
  Need(BridgeRoadContext.CompositionHandedness(orientation|GeometryFlags.IsLefthanded,false).m_General==(CompositionFlags.General.Invert|CompositionFlags.General.Flip),"right-hand traffic lost inversion");
  var prefabs=new PrefabSystem();var a=new NetGeometryPrefab();var b=new NetGeometryPrefab();
  var widths=World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<BridgeRoadWidthSystem>();
  IReadOnlyDictionary<NetGeometryPrefab,BridgeRoadContext>? captured=null;
  using(var scope=new BridgeRoadGeneration(prefabs,a,a,b)){
   Need(widths.Resolutions==2&&widths.Reads==4,"contexts must resolve once per distinct source");
   var ca=BridgeRoadGeneration.Find(a)!;var cb=BridgeRoadGeneration.Find(b)!;
   Need(ca!=cb&&ReferenceEquals(ca,BridgeRoadGeneration.Find(ca.SourceEntity)),"independent source identity");
   var clone=new NetGeometryPrefab();BridgeRoadGeneration.RegisterClone(a,clone);
   Need(ReferenceEquals(ca,BridgeRoadGeneration.Find(clone)),"clone context mismatch");
   captured=scope.Capture();
   Need(ReferenceEquals(ca,captured[clone]),"captured preview context not identical");
   BridgeRoadGeneration.SetPackedLayout(clone,28.5f,new[]{("left",3f),("road",22.5f),("right",3f)});
   var packed=scope.Capture()[clone];
   Need(packed.SurfaceHeight==-0.2f && packed.LowerHeight==-1f && packed.Width==28.5f && packed.Sections.Length==3 && packed.ExtensionWidth==0f,"packed width lost");
   Need(ReferenceEquals(ca,BridgeRoadGeneration.Find(a)) && ReferenceEquals(ca,captured[clone]) &&
        ReferenceEquals(ca,BridgeRoadGeneration.Find(ca.SourceEntity)) && packed!=ca,"modified source or earlier capture");
   Need(BridgeRoadGeneration.ForSampling(new Entity(123456))==null,"unrelated network reused selected context");
   var unrelated=new NetGeometryPrefab();BridgeRoadGeneration.RegisterClone(new NetGeometryPrefab(),unrelated);
   Need(BridgeRoadGeneration.Find(unrelated)==null,"missing clone source acquired a context");
   Need(!ca.AllowsLevel(new[]{NetPieceRequirements.Tunnel},null,null),"AllTunnel accepted");
   Need(!ca.AllowsLevel(null,null,new[]{NetPieceRequirements.Elevated}),"NoneElevated accepted");
   Need(!ca.AllowsLevel(null,new[]{NetPieceRequirements.Tunnel},null),"AnyTunnel accepted");
   Need(ca.AllowsLevel(null,new[]{NetPieceRequirements.Tunnel,NetPieceRequirements.Node},null),"physical Node condition discarded");
   Need(ca.AllowsLevel(null,new[]{NetPieceRequirements.Local},null),"section-local condition discarded");
   var flags=new CompositionFlags{m_General=CompositionFlags.General.Tunnel|CompositionFlags.General.Node,m_Left=(CompositionFlags.Side)17,m_Right=(CompositionFlags.Side)31};
   var locked=ca.ApplyLevel(flags);Need(locked.m_General==(CompositionFlags.General.Elevated|CompositionFlags.General.Node)&&locked.m_Left==flags.m_Left&&locked.m_Right==flags.m_Right,"local flags lost");
   using(var nested=new BridgeRoadGeneration(prefabs,b)){Need(BridgeRoadGeneration.Find(a)==null,"scope isolation");}
   Need(ReferenceEquals(ca,BridgeRoadGeneration.Find(a)),"nested scope failed restore");
   var bad=new NetGeometryPrefab{Invalid=true};try{using var failed=new BridgeRoadGeneration(prefabs,bad);throw new Exception("failure accepted");}catch(InvalidOperationException){}
   foreach(var width in new[]{0f,-1f,float.NaN,float.PositiveInfinity,float.NegativeInfinity})
   {
    try{using var failed=new BridgeRoadGeneration(prefabs,new NetGeometryPrefab{Width=width});throw new Exception("unmeasurable width accepted");}
    catch(InvalidOperationException){}
   }
   Need(ReferenceEquals(ca,BridgeRoadGeneration.Find(a)),"constructor failure changed active context");
   var raw=new NetGeometryData{m_Flags=GeometryFlags.ElevatedIsRaised|GeometryFlags.Other,Height=123};var sel=BridgeRoadContext.SelectionGeometry(raw);
   Need(raw.m_Flags==(GeometryFlags.ElevatedIsRaised|GeometryFlags.Other)&&raw.Height==sel.Height&&sel.m_Flags==(GeometryFlags.RequireElevated|GeometryFlags.Other),"selection changed unrelated metadata");
  }
  Need(BridgeRoadGeneration.Find(a)==null&&BridgeRoadGeneration.Find(b)==null,"scope leaked");
  Need(captured!=null&&captured[a].Flags.m_General==CompositionFlags.General.Elevated,"preview context lost after scope disposal");
  Need(BridgeRoadGeneration.ForSampling(new Entity(123456))==null,"standalone native tool unexpectedly requires generation scope");
  Console.WriteLine("PASS isolated sources, width failures, captured preview lifetime, clone/entity reuse, scope restore, level-only metadata and flags with ECS stand-ins.");
 }
}
