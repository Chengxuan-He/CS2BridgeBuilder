using System;
using System.Collections.Generic;

namespace BridgeBuilder.Runtime;

// Current in-memory native unlock graph used during generation.
// Group edges retain native RequireAll/RequireAny flags (including their conjunction).
internal sealed class BridgeUnlockExpression
{
    internal byte Kind; // 0 = native group, 1 = progression leaf identity
    internal string Identity = string.Empty;
    internal byte[] Flags = Array.Empty<byte>();
    internal BridgeUnlockExpression[] Children = Array.Empty<BridgeUnlockExpression>();

    internal bool Visit(Func<BridgeUnlockExpression, bool> resolve) =>
        BridgeUnlockGraph.Visit(this, node => node.Kind <= 1 && node.Flags.Length == node.Children.Length &&
            (node.Kind == 0 || node.Children.Length == 0) ? node.Children : null, (node, _) => resolve(node));

    // null means unresolved: no guessed unlock, no deletion. Evaluate every child before returning.
    internal bool? Evaluate(Func<string, bool?> leaf)
    {
        var values = new Dictionary<BridgeUnlockExpression, bool>();
        bool Resolve(BridgeUnlockExpression node)
        {
            if (node.Kind == 1)
            {
                var value = leaf(node.Identity);
                if (!value.HasValue) return false;
                values.Add(node, value.Value);
                return true;
            }
            var all = true;
            var any = false;
            var hasAny = false;
            for (var i = 0; i < node.Children.Length; i++)
            {
                var value = values[node.Children[i]];
                if ((node.Flags[i] & 1) != 0) all &= value;
                if ((node.Flags[i] & 2) != 0) { hasAny = true; any |= value; }
            }
            values.Add(node, all && (!hasAny || any));
            return true;
        }
        return Visit(Resolve) ? values[this] : null;
    }
}

// A road may refer to the same prerequisite through many branches. Resolve a
// shared node once per operation, preserving every incoming edge and its flags.
internal static class BridgeUnlockGraph
{
    internal static bool Visit<T>(T root, Func<T, T[]?> expand, Func<T, T[], bool> resolve,
        HashSet<T>? completed = null) where T : notnull
    {
        completed ??= new HashSet<T>();
        var path = new HashSet<T>();
        var stack = new Stack<(T Node, T[]? Children)>();
        stack.Push((root, null));
        while (stack.Count != 0)
        {
            var (node, children) = stack.Pop();
            if (node is null) return false;
            if (completed.Contains(node)) continue;
            if (children != null)
            {
                if (!resolve(node, children)) return false;
                path.Remove(node);
                completed.Add(node);
                continue;
            }
            if (!path.Add(node)) return false;
            children = expand(node);
            if (children == null) return false;
            stack.Push((node, children));
            for (int i = children.Length - 1; i >= 0; i--) stack.Push((children[i], null));
        }
        return true;
    }
}
