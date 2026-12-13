using System.Reflection;

namespace Game.Assets { public class SaveInfo { } }
namespace Colossal.IO.AssetDatabase { public interface ILocalAssetDatabase { } }
namespace Game.UI
{
    public static class ScreenCaptureHelper
    {
        public record AsyncRequest(Task<bool> Operation, bool InlineEnd);
    }
}
namespace Game.SceneFlow
{
    public partial class GameManager
    {
        public Task<bool> Save(string name, Assets.SaveInfo meta, Colossal.IO.AssetDatabase.ILocalAssetDatabase database,
            UI.ScreenCaptureHelper.AsyncRequest request)
        {
            long state = 0;
            HarmonyLib.Harmony.Before?.Invoke(out state);
            onGameSaveLoad?.Invoke(name, "", true, true);
            if (request.InlineEnd) onGameSaveLoad?.Invoke(name, "", false, true);
            HarmonyLib.Harmony.After?.Invoke(name, request.Operation, state);
            return request.Operation;
        }
    }
}
namespace HarmonyLib
{
    public enum HarmonyPatchType { All }
    public class HarmonyMethod(Type type, string name)
    {
        internal MethodInfo Method => type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!;
    }
    public class Harmony(string id)
    {
        internal delegate void Prefix(out long state);
        internal static Prefix? Before;
        internal static Action<string, Task<bool>, long>? After;
        internal static bool Refuse { get; set; }
        private static MethodInfo? _target;
        public void Patch(MethodInfo original, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            if (Refuse) throw new NotSupportedException("Task observation unavailable");
            _target = original;
            Before = prefix.Method.CreateDelegate<Prefix>();
            After = postfix.Method.CreateDelegate<Action<string, Task<bool>, long>>();
        }
        public void Unpatch(MethodInfo original, HarmonyPatchType type, string owner)
        {
            if (owner != id || _target != original) return;
            Before = null;
            After = null;
            _target = null;
        }
    }
}
