using System;
using System.Diagnostics;

namespace BridgeBuilder.Bridges;

// One live LOD and one set of graph totals. Flush the counters where the
// assembler changes levels so a diagnostic never needs to walk past results.
internal sealed class MovableAssemblyTiming
{
    private readonly string _owner, _style;
    private readonly long _start = Stopwatch.GetTimestamp();
    private long _last, _levelTicks, _logTicks;
    private long _setup, _grouping, _publication, _disposal;
    private int _lod = -1;
    private string _stage = "setup";
    private bool _finished;
    private readonly int _gc0 = GC.CollectionCount(0), _gc1 = GC.CollectionCount(1), _gc2 = GC.CollectionCount(2);

    internal struct Level
    {
        internal long Total, Materials, Conversion, Copy, Binding, Meshes, Encoding, Read, Build, Retile, Release, Supplements, Decals, Other;
        internal int RoadIn, RoadOut, LaneIn, LaneOut, RoadHits, RoadMisses, LaneHits, LaneMisses;
        internal bool RoadReused, LaneReused;
    }

    internal Level Current;

    internal MovableAssemblyTiming(string owner, string style)
    {
        _owner = owner;
        _style = style;
        _last = _start;
    }

    internal void Stage(string stage, int? lod = null)
    {
        long now = Stopwatch.GetTimestamp();
        long ticks = now - _last;
        _last = now;
        if (_lod >= 0) Current.Total += ticks;
        switch (_stage)
        {
            case "setup": _setup += ticks; break;
            case "grouping": _grouping += ticks; break;
            case "nativeFinalize": _publication += ticks; break;
            case "dispose": _disposal += ticks; break;
            case "roadMaterials": case "laneMaterials": Current.Materials += ticks; break;
            case "roadConversion": case "laneConversion": Current.Conversion += ticks; break;
            case "roadCopy": case "laneSetupCopy": Current.Copy += ticks; break;
            case "roadBindAndEncode": case "laneBindAndEncode": Current.Binding += ticks; break;
            case "roadMeshes": case "laneMeshes": Current.Meshes += ticks; break;
            case "structureRead": Current.Read += ticks; break;
            case "structureBuild": Current.Build += ticks; break;
            case "structureRetile": Current.Retile += ticks; break;
            case "structureRelease": Current.Release += ticks; break;
            case "supplementSetup": Current.Supplements += ticks; break;
            case "decalModels": Current.Decals += ticks; break;
            default: Current.Other += ticks; break;
        }

        _stage = stage;
        if (!lod.HasValue || lod.Value == _lod) return;
        if (_lod >= 0)
        {
            _levelTicks += Current.Total;
            try
            {
                ref var row = ref Current;
                Mod.Log.Info(FormattableString.Invariant(
                    $"Assembly detail: graph={_owner}; style={_style}; lod={_lod}; road={row.RoadIn}/{row.RoadOut}; lane={row.LaneIn}/{row.LaneOut}; roadHitsMisses={row.RoadHits}/{row.RoadMisses}; laneHitsMisses={row.LaneHits}/{row.LaneMisses}; reused={row.RoadReused}/{row.LaneReused}; lookupMs={Ms(row.Materials):F3}; conversionMs={Ms(row.Conversion):F3}; copyMs={Ms(row.Copy):F3}; bindEncodeMs={Ms(row.Binding):F3}; meshMs={Ms(row.Meshes):F3}; encodingSubsetMs={Ms(row.Encoding):F3}; readMs={Ms(row.Read):F3}; buildMs={Ms(row.Build):F3}; retileMs={Ms(row.Retile):F3}; releaseMs={Ms(row.Release):F3}; supplementMs={Ms(row.Supplements):F3}; decalMs={Ms(row.Decals):F3}; overheadMs={Ms(row.Other):F3}; rowTotalMs={Ms(row.Total):F3}."));
            }
            catch (Exception) { /* Reporting cannot stop publication or cleanup. */ }
            Current = default;
            _last = Stopwatch.GetTimestamp();
            _logTicks += _last - now;
        }
        _lod = lod.Value;
    }

    private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    internal void Finish(bool success)
    {
        if (_finished) return;
        _finished = true;
        Stage("finished", -1);
        long total = _last - _start - _logTicks;
        long accounted = _setup + _levelTicks + _grouping + _publication + _disposal;
        try
        {
            Mod.Log.Info(FormattableString.Invariant(
                $"Assembly detail total: graph={_owner}; style={_style}; success={success}; setupMs={Ms(_setup):F3}; levelsMs={Ms(_levelTicks):F3}; groupingMs={Ms(_grouping):F3}; publicationMs={Ms(_publication):F3}; disposalMs={Ms(_disposal):F3}; totalMs={Ms(total):F3}; stageSumMs={Ms(accounted):F3}; unaccountedMs={Ms(total - accounted):F3}; processGc={GC.CollectionCount(0) - _gc0}/{GC.CollectionCount(1) - _gc1}/{GC.CollectionCount(2) - _gc2}; loggingExcluded=true."));
        }
        catch (Exception) { /* Reporting cannot change the outcome. */ }
    }
}
