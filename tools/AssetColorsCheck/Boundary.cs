namespace Unity.Mathematics { public struct int3 {public static int3 zero=>default;} }
namespace UnityEngine { public record struct Color {public float r,g,b,a; public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;} public static Color white=>new(1,1,1); public Color linear=>new(L(r),L(g),L(b),a); static float L(float x)=> x<=.04045f?x/12.92f:MathF.Pow((x+.055f)/1.055f,2.4f); } }
namespace Game.Rendering {public struct ColorSet {public UnityEngine.Color m_Channel0,m_Channel1,m_Channel2; public UnityEngine.Color this[int i]{get=>i==0?m_Channel0:i==1?m_Channel1:m_Channel2;set{if(i==0)m_Channel0=value;else if(i==1)m_Channel1=value;else m_Channel2=value;}}}}
namespace Game.Prefabs {
public partial class PrefabBase
{
    readonly Dictionary<Type,object> components=new();
    public bool TryGet<T>(out T v){bool found=components.TryGetValue(typeof(T),out var o);v=found?(T)o!:default!;return found;}
    public T AddOrGetComponent<T>() where T:new()
    {
        if (!TryGet<T>(out var v))
        {
            components[typeof(T)] = v = new T();
            if (v is ColorProperties colors) colors.prefab = this;
        }
        return v;
    }
    public void BorrowColors(ColorProperties colors) => components[typeof(ColorProperties)] = colors;
    public void Remove<T>()=>components.Remove(typeof(T));
}
public class NetGeometryPrefab:PrefabBase {}
public class ColorProperties {public PrefabBase prefab=null!;public string name="";public bool active;public List<VariationSet> m_ColorVariations=new();public Unity.Mathematics.int3 m_VariationRanges,m_AlphaRanges;public object? m_VariationGroups;public List<ColorChannelBinding> m_ChannelsBinding=new();public int m_ExternalColorSource;public class VariationSet{public UnityEngine.Color[] m_Colors=[];}public class ColorChannelBinding{public int m_ChannelId;}public UnityEngine.Color GetColor(int variation,sbyte channel)=>m_ColorVariations[variation].m_Colors[m_ChannelsBinding[channel].m_ChannelId];}
}
