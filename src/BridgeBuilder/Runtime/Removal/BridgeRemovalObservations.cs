using System;
using System.Collections.Generic;
using Unity.Entities;

namespace BridgeBuilder.Runtime;

// Once an edge is gone, a fresh topology query cannot recover its children's
// former owner. Keep each applied plan until its owners finish in this world.
internal sealed class BridgeRemovalObservations
{
    private readonly List<(BridgeInstanceRemoval Plan, HashSet<string> Owners)> _plans = new();

    internal IEnumerable<string> Owners
    {
        get
        {
            foreach (var entry in _plans)
                foreach (var owner in entry.Owners) yield return owner;
        }
    }

    internal bool Apply(EntityManager manager, BridgeInstanceRemoval plan,
        IReadOnlyList<string> owners, Action beginMutation)
    {
        return plan.Apply(manager, () =>
        {
            // Skip empty or rejected plans. Record the identities before the first
            // ECS write so a partially applied plan survives an exception too.
            _plans.Add((plan, new HashSet<string>(owners, StringComparer.Ordinal)));
            beginMutation();
        });
    }

    internal bool IsComplete(EntityManager manager, IReadOnlyList<string> owners, Predicate<Entity>? retiringAsset = null)
    {
        bool complete = true;
        foreach (var entry in _plans)
            if (entry.Owners.Overlaps(owners))
                // Poll every plan: another branch may gain children this frame.
                complete &= entry.Plan.IsComplete(manager, retiringAsset);
        return complete;
    }

    internal void Completed(string owner, BridgeInstanceRemoval.RetiredStructures? retired = null)
    {
        for (int i = _plans.Count - 1; i >= 0; i--)
            if (_plans[i].Owners.Remove(owner) && _plans[i].Owners.Count == 0)
            {
                retired?.Remember(_plans[i].Plan);
                _plans.RemoveAt(i);
            }
    }

    internal void WorldChanging() => _plans.Clear();
}
