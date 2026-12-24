using System;
using System.Linq;
using BridgeBuilder.Settings;
using BridgeBuilder.Runtime;

// Offline localization, state and camera math. No game binaries or persistent assets.
internal static class Program
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void CheckViewCube()
    {
        var motion = new BridgePreviewAnimation();
        int count = 0;
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        for (int z = -1; z <= 1; z++)
        {
            string command = $"view:{x+1}{y+1}{z+1}";
            if (command == "view:111") continue;
            Check(BridgePreviewAnimation.TryView(command, 37f, out float a, out float b), command);
            double yaw = a * Math.PI / 180, pitch = b * Math.PI / 180;
            double length = Math.Sqrt(x*x+y*y+z*z);
            Check(Math.Abs(-Math.Sin(yaw)*Math.Cos(pitch)-x/length)<1e-6 &&
                Math.Abs(Math.Sin(pitch)-y/length)<1e-6 &&
                Math.Abs(-Math.Cos(yaw)*Math.Cos(pitch)-z/length)<1e-6, "Wrong direction " + command);
            if (x == 0 && z == 0) Check(a == 37f, "Pole lost heading");
            count++;
        }
        foreach (var invalid in new[] {"view:111","view:333","view:11","view:1120","bad:0000",""})
            Check(!BridgePreviewAnimation.TryView(invalid, 0, out _, out _), "Invalid cube target");
        foreach (bool perspective in new[] {false,true})
        {
            if (perspective)
            {
                motion.Switch(true, 0);
                Check(!motion.BeginView(.1), "Cube interrupted dolly");
                motion.Sample(.4);
                motion.Published();
            }
            double p = motion.Strength;
            Check(motion.BeginView(1) && motion.Navigating && !motion.BeginView(1.1) &&
                !motion.BeginReset(1.1) && !motion.Switch(!perspective, 1.1), "View lock");
            Check(motion.Sample(1.2)==p && Math.Abs(motion.Progress-.5)<1e-10, "View midpoint");
            motion.Published();
            Check(motion.Locked && motion.Sample(1.4)==p && motion.Locked, "Early view unlock");
            motion.Published();
            Check(!motion.Locked && !motion.Moving, "View did not stop");
        }
        Console.WriteLine($"PASS {count} cube directions, poles, malformed targets and animation locks");
    }

    private static void CheckCameraAnimations()
    {
        var motion = new BridgePreviewAnimation();
        Check(!motion.Moving && motion.Strength == 0, "Parallel default");
        Check(motion.Switch(true, 0) && !motion.Switch(true, .08), "Duplicate camera command");
        Check(Math.Abs(motion.Sample(.1) - .103515625) < 1e-10, "Quintic easing");
        Check(motion.Sample(.2) == .5, "Dolly midpoint");
        Check(motion.Switch(false, .22) && motion.Sample(.22) == .5, "Interrupted dolly jumped");
        Check(Math.Abs(motion.Sample(.42) - .25) < 1e-10, "Reverse midpoint");
        Check(motion.Sample(.63) == 0 && !motion.Moving, "Parallel idle");
        motion.Switch(true, 1);
        Check(motion.Sample(1.4) == 1 && !motion.Moving, "Perspective idle");
        motion.Switch(false, 2);
        Check(motion.Sample(2.2) > 0 && motion.Sample(2.41) == 0 && !motion.Moving, "Reverse endpoint");
        motion.Published();
        foreach (bool perspective in new[] { false, true })
        {
            if (perspective)
            {
                motion.Switch(true, 0);
                Check(!motion.BeginReset(.1), "Reset interrupted dolly");
                motion.Sample(.4);
                motion.Published();
            }
            double projection = motion.Strength;
            Check(motion.BeginReset(1) && motion.Locked && motion.Resetting, "Reset did not lock");
            Check(!motion.BeginReset(1.1) && !motion.Switch(!perspective, 1.1), "Reset interrupted");
            Check(motion.Sample(1.2) == projection && Math.Abs(motion.Progress - .5) < 1e-10,
                "Reset changed projection or timing");
            Check(motion.ResetZoom(4f) == 2f && motion.ResetZoom(.25f) == .5f, "Geometric zoom");
            motion.Published();
            Check(motion.Moving && motion.Locked, "Intermediate reset unlocked");
            Check(motion.Sample(1.4) == projection && !motion.Moving && motion.ResetZoom(4f) == 1f,
                "Reset endpoint");
            Check(motion.Locked && !motion.Switch(!perspective, 1.41), "Reset unlocked before publication");
            motion.Published();
            Check(!motion.Locked && !motion.Resetting, "Reset did not unlock");
            motion.BeginReset(2);
            motion.Reset();
            Check(!motion.Locked && motion.State == "parallel", "Visit inherited a reset");
        }
        motion.Switch(true, 3);
        Check(motion.Locked, "Dolly must lock input immediately");
        motion.Sample(3.2);
        motion.Published();
        Check(motion.Locked && motion.Moving, "Intermediate frame unlocked input");
        motion.Sample(3.41);
        Check(motion.Locked && !motion.Moving, "Endpoint unlocked before publication");
        motion.Published();
        Check(!motion.Locked, "Published endpoint retained lock");
        motion.Switch(false, 4);
        motion.Sample(4.2);
        motion.Switch(true, 4.2);
        Check(motion.Locked && motion.Moving, "Reversal lost lock");
        motion.Reset();
        Check(motion.Strength == 0 && !motion.Moving && !motion.Locked, "New visit retained projection");

        var setting = new BridgePreviewFov();
        Check(setting.Sample(72, 0, 0) == 72 && setting.Sample(120, 1, 0) == 72, "FOV edit jumped");
        Check(setting.Sample(120, 1, .2) == 96 && setting.NeedsFrame(120), "FOV midpoint");
        Check(setting.Sample(30, .5, .2) == 96 && setting.Sample(30, .5, .7) == 30 && !setting.NeedsFrame(30), "FOV retarget or idle");
        Check(setting.Sample(120, 0, .8) == 120 && !setting.NeedsFrame(120), "Parallel visit retained lens");
        // Native RenderingUtils.CalculateDistanceFactor for a representative lane.
        double Range(bool decal) => Math.Pow(2, (128 - BridgePreviewProjection.DistanceLod(decal, 96)) / 6d);
        Check(BridgePreviewProjection.DistanceLod(false, 96) == 96, "Changed non-decal lane LOD");
        const double aspect = 16d / 9;
        foreach (bool toPerspective in new[] { true, false })
        {
            Check(motion.Switch(toPerspective, 0), "Projection switch rejected");
            for (int frame = 0; frame <= 48; frame++)
            {
                var p = motion.Sample(frame / 120d);
                var lens = BridgePreviewProjection.Lens(p, 100, 120, 1, 241, 72, aspect, 221);
                Check(lens.Distance + 221 < Range(true), "Lane decal faded during switch");
                motion.Published();
            }
        }
        Console.WriteLine("PASS lane decal distance range in both projection directions");
        foreach (int fov in new[] { 30, 72, 120 })
        foreach (double z in new[] { 0.0, 5.0, 120.0, 2000.0 })
        foreach (double zoom in new[] { .1, 1.0, 10.0 })
        for (int i = 0; i <= 400; i++)
        {
            const double radius = 100;
            double p = i / 400d;
            var lens = BridgePreviewProjection.Lens(p, radius, z, zoom, 2*z + 1, fov, aspect, z + 101);
            if (p > 0) Check(Math.Abs(1 / lens.Distance - lens.K) * (z + 101) <= 1d / 512 + 1e-10, "HDRP eye diverged from projection");
            Check(lens.Distance + z + 101 < Range(true), "Projected marking exceeded preview range");
            double near = p > 0 && p < 1 ? Math.Max(.01, lens.Distance - (z + 101)) : .01;
            double far = lens.Distance + z + 101;
            var depth = BridgePreviewProjection.Depth(lens.K, lens.Distance, near, far);
            double W(double q) => depth.W + lens.K * q;
            double Z(double q) => (depth.A * q + depth.B) / W(q);
            Check(W(near) > 0 && Math.Abs(Z(near) + 1) < 1e-8 && Math.Abs(Z(far) - 1) < 1e-8, "Depth mapping");
            Check(Math.Abs(W(lens.Distance) - 1) < 1e-10, "Pivot drift");
            if (z <= 5) Check(Math.Abs(lens.Height - 110*zoom) < 1e-9, "Unnecessary framing change");
            if (zoom == 1) Check(lens.Distance > z && lens.Height * W(lens.Distance-z) >= radius, "Near end cropped");
            if (i == 400) Check(Math.Abs(lens.Height / lens.Distance - Math.Tan(fov*Math.PI/360)/aspect) < 1e-10, "Horizontal FOV endpoint");
            if (i > 0) Check(Math.Abs(Math.Tan(lens.VerticalFov*Math.PI/360)*aspect - p*Math.Tan(fov*Math.PI/360)) < 1e-6, "Unity vertical FOV");
        }
        Console.WriteLine("PASS camera timing, dolly reversal, reset in both projections, locks, idle and 14436 projection samples");
    }

    private static void Main()
    {
        CheckCameraAnimations();
        CheckViewCube();
        Check(UiStringCatalog.ForLocale("en-US").StyleName("DIYTruss") == "Burrard Street Truss Arch Bridge"
            && UiStringCatalog.ForLocale("zh-HANS").StyleName("DIYTruss") == "布勒街桁架拱桥", "Burrard truss arch requested names");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Family("DIYTruss") == "Arch"
            && BridgeBuilder.Bridges.BridgeStyleDefinitions.Family("DIYTrussApproach") == "Viaduct", "Main arch and approach categories remain distinct");
        foreach (var id in new[] { "ArchedTrussDouble", "ArchedTrussHollow" })
            foreach (var road in new[] { false, true })
                Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CarriedDeckUsesBridgeAggregate(id, road),
                    "Both non-Network decks retain native bridge naming for every network kind");
        foreach(var locale in RuntimeUiText.LocaleIds)
        {
            var labels = RuntimeUiText.ForLocale(locale);
            var notice = RuntimeUiText.Format(locale, "UpdateWaterfrontText", labels["FamilyPier"], labels["FamilyQuay"], labels["FamilyDam"]);
            Check(!string.IsNullOrWhiteSpace(labels["UpdateNoticeTitle"]) && notice.Contains("Bridge Builder")
                && notice.Contains(labels["FamilyPier"]) && notice.Contains(labels["FamilyQuay"])
                && notice.Contains(labels["FamilyDam"]) && !notice.Contains("{") && new[] { "UpdatePreviewHeading", "UpdatePreviewText",
                    "UpdateBxpHeading", "UpdateBxpText", "UpdateWaterfrontHeading" }
                    .All(key => !string.IsNullOrWhiteSpace(labels[key])), "Update notice: " + locale);
            var success=RuntimeUiText.ForLocale(locale)["RemoveAllBridgesDone"];
            Check(!string.IsNullOrWhiteSpace(success) && !success.Contains('\n'),"Concise bulk success: "+locale);
        }
        Check(RuntimeUiText.ForLocale("zh-HANS")["RemoveAllBridgesDone"]=="清理成功","Exact requested bulk success text");
        Check(UiStringCatalog.ForLocale("en-US").StyleName("Nanpu")=="Nanpu Bridge"&&UiStringCatalog.ForLocale("en-US").StyleName("Lupu")=="Lupu Bridge","Exact English landmark names");
        Check(UiStringCatalog.ForLocale("zh-HANS").StyleName("Nanpu")=="南浦大桥"&&UiStringCatalog.ForLocale("zh-HANS").StyleName("Lupu")=="卢浦大桥","Exact Chinese landmark names");
        foreach(var id in new[]{"Nanpu","Lupu"}) {
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(id)&&BridgeBuilder.Bridges.BridgeStyleDefinitions.SupportsDeckMode(id,false)&&!BridgeBuilder.Bridges.BridgeStyleDefinitions.SupportsDeckMode(id,true),"Named bridge single-deck admission");
            foreach(var locale in RuntimeUiText.LocaleIds) Check(UiStringCatalog.ForLocale(locale).StyleName(id)!=id,"Named bridge translation: "+locale+"/"+id);
        }
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match("上海南浦大桥")?.Id=="Nanpu"&&BridgeBuilder.Bridges.BridgeStyleDefinitions.Match("卢浦大桥")?.Id=="Lupu","Named bridge source identities");
        foreach(var id in new[]{"Extradosed01","Extradosed02","Extradosed03","ExtradosedLarge","CableStayed"})
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Family(id)=="CableStayed","Shared cable-stayed family: "+id);
        var names=new[]{(Name:"波",Id:"b"),(Name:"阿",Id:"z"),(Name:"阿",Id:"a")};
        var ordered=names.OrderBy(x=>x.Name,UiStringCatalog.NameOrder("zh-Hans")).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
        Check(ordered.Select(x=>x.Id).SequenceEqual(new[]{"a","z","b"}),"Chinese dictionary order and stable ID ties");
        Check(UiStringCatalog.NameOrder("sv-SE").Compare("ä","z")>0 && UiStringCatalog.NameOrder("de-DE").Compare("ä","z")<0,"Active locale collation");
        foreach(var definition in BridgeBuilder.Bridges.BridgeStyleDefinitions.All.Where(x=>BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(x.Id))) {
            var key="Family"+BridgeBuilder.Bridges.BridgeStyleDefinitions.Family(definition.Id);
            foreach(var locale in RuntimeUiText.LocaleIds) Check(RuntimeUiText.ForLocale(locale).ContainsKey(key),"Missing family: "+key+"/"+locale);
        }
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.All.Count == 58, "Only 58 concrete style definitions");
        var waterfront = new[] { "Quay", "QuayShallow", "QuayDeep", "Pier", "LeisurePier02",
            "LeisurePier03", "LeisurePier04", "FerryPier", "FishingPier", "OilPier" };
        foreach (var locale in RuntimeUiText.LocaleIds)
        {
            var labels = waterfront.Select(UiStringCatalog.ForLocale(locale).StyleName).ToArray();
            Check(labels.Distinct().Count() == waterfront.Length && labels.All(label =>
                !string.IsNullOrWhiteSpace(label) && !waterfront.Contains(label) && !label.Any(char.IsDigit)),
                "Distinct waterfront display names without internal IDs or series numbers: " + locale);
            var families = RuntimeUiText.ForLocale(locale);
            Check(families["FamilyQuay"] != families["FamilyPier"], "Distinct waterfront filters: " + locale);
        }
        Check(waterfront.Select(UiStringCatalog.ForLocale("zh-HANS").StyleName).SequenceEqual(new[] {
            "混凝土方块埠头", "浅层交错埠头", "深度交错埠头", "木制娱乐码头",
            "混凝土娱乐码头（混凝土支柱）", "混凝土娱乐码头（金属支柱）", "实心混凝土娱乐码头",
            "摆渡终点站码头", "渔港码头", "石油港口码头" }), "Grouped game names for piers and quays");
        foreach (var id in waterfront.Append("Dam"))
        {
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.All.Count(x => x.Id == id) == 1, "One entry per category");
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(id)
                && BridgeBuilder.Bridges.BridgeStyleDefinitions.Family(id) == (id.StartsWith("Quay") ? "Quay" : id == "Dam" ? "Dam" : "Pier")
                && !BridgeBuilder.Bridges.BridgeStyleDefinitions.SupportsDeckMode(id, true), "Single-deck waterfront category");
        }
        foreach (var id in new[] { "PedestrianDraw", "Draw", "Lift" })
        {
            Check(!BridgeBuilder.Bridges.BridgeStyleDefinitions.All.Any(x => x.Id == id), "Historical group is not a style: " + id);
            Check(!BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(id), "Historical group cannot be selected: " + id);
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.GenerationUnsupportedReason(id) != null, "Historical group cannot be generated: " + id);
            var unregistered = false;
            try { BridgeBuilder.Bridges.BridgeStyleSources.For(id); }
            catch (ArgumentOutOfRangeException) { unregistered = true; }
            Check(unregistered, "Historical group cannot become base-game source: " + id);
            foreach (var locale in RuntimeUiText.LocaleIds)
                Check(UiStringCatalog.ForLocale(locale).StyleName(id) == id, "Historical group translation removed: " + locale + "/" + id);
        }
        foreach (var nativeName in new[] { "PedestrianDrawBridge", "DrawBridge", "Bascule", "LiftBridge" })
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match(nativeName) == null, "Generic root must not guess a numbered archetype: " + nativeName);
        foreach (var definition in BridgeBuilder.Bridges.BridgeStyleDefinitions.All)
            Check(definition.Dependencies.All(group => group.Length > 0), "Empty dependency group: " + definition.Id);
        foreach (var family in new[] { ("Draw", "DrawBridge", 3), ("Lift", "LiftBridge", 5), ("PedestrianDraw", "PedestrianDrawBridge", 2) })
        for (var i = 1; i <= family.Item3; i++)
        {
            var id = family.Item1 + i.ToString("00");
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match(family.Item2 + i.ToString("00"))?.Id == id,
                "Native movable root must resolve to its own style: " + id);
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(id), "Movable catalogue entry: " + id);
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.GenerationUnsupportedReason(id, id == "Lift03") == null,
                "Movable requests must reach the router: " + id);
            foreach (var locale in RuntimeUiText.LocaleIds)
            {
                var table=UiStringCatalog.ForLocale(locale);
                var label=table.StyleName(id);
                Check(label != id && !label.Any(char.IsDigit), "Missing structural name: "+locale+"/"+id);
                for(var previous=1;previous<i;previous++)
                    Check(label != table.StyleName(family.Item1+previous.ToString("00")), "Ambiguous structural name: "+locale+"/"+id);
            }
        }
        foreach (var item in new[] {
            ("GOViaduct", "GO 224m Viaduct Bridge"),
            ("ArtDecoViaduct", "BXP Art Deco Viaduct - 6 Lanes"),
            ("ArtDecoViaduct", "BXP Art Deco Viaduct - Train - 4 Tracks"),
            ("TrussViaduct", "BXP Truss Viaduct - Highway Twoway - 2 lanes"),
            ("TrussViaduct", "BXP Truss Viaduct - Subway"),
            ("ArcPedestrian", "Arc Pedestrian Bridge"),
            ("ArcPedestrian", "BXP Arc Pedestrian Bridge Revised"),
            ("CoveredPedestrian", "Covered Pedestrian Bridge"),
            ("CoveredPedestrian", "BXP Covered Pedestrian Bridge Revised") })
        {
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match(item.Item2)?.Id == item.Item1,
                "Same-style variant grouping: " + item.Item2);
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanGenerate(item.Item1), "Fixed generation entry: " + item.Item1);
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(item.Item1), "Fixed catalogue entry: " + item.Item1);
            Check(!BridgeBuilder.Bridges.BridgeStyleDefinitions.SupportsDeckMode(item.Item1, true), "No invented second deck: " + item.Item1);
            foreach (var locale in RuntimeUiText.LocaleIds)
                Check(UiStringCatalog.ForLocale(locale).StyleName(item.Item1) != item.Item1, "Missing fixed name: " + locale + "/" + item.Item1);
        }
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match("BXP PedestrianBridgeCoveredWood01 Revised")?.Id == "CoveredWood",
            "Covered pedestrian roof must not absorb the wooden covered style");
        var freshPrefabName = BridgeAssetInfo.NewPrefabName();
        Check(freshPrefabName.StartsWith("b", StringComparison.Ordinal)
            && Guid.TryParseExact(freshPrefabName.Substring(1), "D", out _), "New prefab must be b{uuid}");
        Check(BridgeAssetInfo.IsPrefabName(freshPrefabName), "New bridge identity rejected");
        Check(!BridgeAssetInfo.IsPrefabName("r11111111-2222-3333-4444-555555555555"),
            "Legacy r-prefixed bridge compatibility must not return");
        Check(!BridgeAssetInfo.IsPrefabName("r11111111-2222-3333-4444-555555555555-76561199197854251"),
            "Road Builder road identity is not a BridgeBuilder bridge");
        Check(!BridgeAssetInfo.IsPrefabName("bnot-a-uuid"), "Malformed bridge identity accepted");
        Check(!BridgeAssetInfo.IsPrefabName("tmp11111111-2222-3333-4444-555555555555"),
            "Temporary previews must not enter the permanent asset catalogue");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.AcceptsSource("Extradosed01", true),
            "V-pylon double deck must accept its base-game source");
        Check(!BridgeBuilder.Bridges.BridgeStyleDefinitions.AcceptsSource("Extradosed01", false),
            "V-pylon double deck must not accept a mod/DLC duplicate");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.AcceptsSource("SuspensionDouble", false),
            "Mod-only blue suspension source must remain supported");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.GenerationUnsupportedReason("GoldenGate") == null,
            "Golden Gate single deck must remain supported");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.GenerationUnsupportedReason("GoldenGate", true) != null,
            "Golden Gate double deck must be rejected");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanGenerate("GoldenGateDouble"),
            "BXP double Golden Gate must be admitted to the catalogue");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.GenerationUnsupportedReason("GoldenGateDouble", true) == null,
            "BXP double Golden Gate must support two decks");
        Check(!BridgeBuilder.Bridges.BridgeStyleDefinitions.SupportsDeckMode("GoldenGateDouble", false),
            "BXP double archetype must not be used for a single deck");
        foreach (var donor in new[] { "BXP Golden Gate Bridge Train", "BXP Golden Gate Bridge Subway" })
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match(donor)?.Id == "GoldenGateDouble",
                "BXP donor routed to the single-deck landmark");
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.Match("Golden Gate Bridge")?.Id == "GoldenGate",
            "DLC landmark identity must remain unchanged");
        Check(RuntimeUiText.ForLocale("zh-HANS")["DisplayName"] == "桥梁名称", "Bridge name placeholder");
        foreach (var style in new[] { "SuspensionDouble", "Suspension02", "Extradosed01", "Extradosed02" })
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.SupportsDeckMode(style, true),
                "Golden Gate restriction must not affect " + style);
        var aliases = new (string? Input, string Expected)[]
        {
            (null, "en-US"), ("", "en-US"), ("unregistered", "en-US"),
            ("de-de", "de-DE"), ("fr_CA", "fr-FR"), ("EN-gb", "en-US"),
            ("pt_PT", "pt-BR"), ("zh_CN", "zh-HANS"), ("zh_TW", "zh-HANT"),
            ("zh-HK", "zh-HANT"), ("zh-Hans-TW", "zh-HANS"), ("zh-Hant-CN", "zh-HANT")
        };
        foreach (var (input, expected) in aliases)
        {
            Check(UiStringCatalog.Resolve(input) == expected, "Locale alias: " + input);
            Check(UiStringCatalog.ForLocale(input).LocaleId == expected, "Wrong builder: " + input);
            Check(RuntimeUiText.ForLocale(input)["CreateTab"] == RuntimeUiText.ForLocale(expected)["CreateTab"], "Runtime fallback");
        }

        // Every published panel error is error; successful/status-only updates are quiet.
        BridgeBuilder.Mod.Log.Messages.Clear();
        foreach (var key in new[] { "CreatedActive", "CreatedManage", "CreatedLocked", "Activated", "ActivateLocked", "Renamed", "Deleted", "" })
            BridgeRuntimeRequests.Complete(key);
        Check(BridgeBuilder.Mod.Log.Messages.Count == 0, "Routine completions emitted error errors");
        foreach (var key in new[] { "ActivateUnloaded", "ActivateNotReady", "ActivateToolFailed", "ActivateFailed", "NameRequired", "DeleteIncomplete", "UpperUnavailable" })
        {
            var count = BridgeBuilder.Mod.Log.Messages.Count;
            BridgeRuntimeRequests.Complete(key, "bridge-context");
            Check(BridgeBuilder.Mod.Log.Messages.Count == count + 1, "Missing error footer error: " + key);
            Check(BridgeBuilder.Mod.Log.Messages.Last().Contains(key) && BridgeBuilder.Mod.Log.Messages.Last().Contains("bridge-context"), "Missing diagnostic context");
            _ = BridgeRuntimeRequests.Status;
            _ = BridgeRuntimeRequests.Status;
            Check(BridgeBuilder.Mod.Log.Messages.Count == count + 1, "Footer reads duplicated error logs");
        }
        var beforeResizeRevision = BridgePreviewState.Revision;
        BridgePreviewState.SetViewport("", "12000x8000", 6000);
        Check(BridgePreviewState.Viewport == (6000, 3000), "Preview exceeds hardware limit");
        BridgePreviewState.SetViewport("", "701x351", 16384);
        var mainSize = BridgePreviewState.Viewport;
        Check(mainSize == (700, 350) && BridgePreviewState.Revision == beforeResizeRevision, "viewport resize regenerated geometry or lost main 2:1 ratio");
        BridgePreviewState.SetViewport("", "NaN", 16384);
        BridgePreviewState.SetViewport("", "100x0", 16384);
        Check(BridgePreviewState.Viewport == mainSize, "invalid viewport changed target");
        BridgePreviewState.Select("Road", "", "Suspension");
        var errorRevision = BridgePreviewState.Revision;
        BridgePreviewState.Enter(BridgePreviewState.Key, "");
        Check(!BridgePreviewState.InDetail, "Uninitialized world accepted a click");
        var errorsBefore = BridgeBuilder.Mod.Log.Messages.Count;
        BridgePreviewState.Publish(errorRevision - 1, "", "PreviewInvalid");
        Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore && BridgePreviewState.Loading, "Stale preview changed state or logged");
        // The operation already reported the actual cause. Publishing its translated
        // status, including a repeated callback, must not report a second failure.
        foreach (var stage in new[] { "PreviewFailed", "PreviewBuildFailed", "PreviewAssemblyFailed",
                     "RenderFailed", "RenderTimeout" })
        {
            BridgePreviewState.Publish(errorRevision, "", stage);
            BridgePreviewState.Publish(errorRevision, "", stage);
            Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore && BridgePreviewState.Status == RuntimeUiText.Get(stage),
                "Already reported preview failure lost its status or logged again: " + stage);
        }
        BridgePreviewState.Publish(errorRevision, "", "PreviewInvalid");
        BridgePreviewState.Publish(errorRevision, "", "PreviewInvalid");
        Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore + 1 &&
            BridgeBuilder.Mod.Log.Messages.Last().Contains("PreviewInvalid") && BridgeBuilder.Mod.Log.Messages.Last().Contains("Road"),
            "Invalid preview selection must log its stage and input once");
        BridgePreviewState.Publish(errorRevision, "image", "PreviewReady");
        Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore + 1, "Successful preview emitted error");
        var readyToken = BridgePreviewState.ReadyToken;
        BridgePreviewState.Enter("stale-key", readyToken);
        BridgePreviewState.Enter(BridgePreviewState.Key, "stale");
        Check(!BridgePreviewState.InDetail, "Stale world accepted a click");
        BridgePreviewState.Enter(BridgePreviewState.Key, readyToken);
        var visit = BridgePreviewState.DetailToken;
        Check(visit.Length > 0 && BridgePreviewState.AwaitingDetailSize && BridgePreviewState.DetailImage == "",
            "Detail displayed an enlarged main image before measurement");
        Check(!BridgePreviewState.HasCameraInput, "Detail captured input outside the viewport");
        BridgePreviewState.SetCameraInput(visit, true);
        BridgePreviewState.SetCameraInput("obsolete", false);
        Check(BridgePreviewState.HasCameraInput, "Stale leave cancelled camera input");
        BridgePreviewState.SetViewport("obsolete", "1400x880", 16384);
        Check(BridgePreviewState.AwaitingDetailSize, "Stale measurement admitted");
        BridgePreviewState.SetViewport(visit, "3532x1856", 16384);
        Check(BridgePreviewState.Viewport == (3296, 1854), "Detail capture did not resize");
        BridgePreviewState.SetViewport(visit, "3532x1849", 16384);
        Check(BridgePreviewState.Viewport == (3280, 1845), "Height change ignored");
        BridgePreviewState.PublishDetail(visit, "rotated");
        Check(BridgePreviewState.Image == "image" && BridgePreviewState.DetailImage == "rotated", "Detail replaced main image");
        BridgePreviewState.Exit(visit);
        BridgePreviewState.SetViewport(visit, "1300x700", 16384);
        Check(BridgePreviewState.Viewport == mainSize, "Detail resize leaked to main view");
        BridgePreviewState.Enter(BridgePreviewState.Key, readyToken);
        BridgePreviewState.SetCameraInput(visit, true);
        Check(!BridgePreviewState.HasCameraInput, "Reopened detail retained previous input");
        BridgePreviewState.PublishDetail(visit, "late");
        BridgePreviewState.Exit(visit);
        Check(BridgePreviewState.InDetail && BridgePreviewState.DetailImage == "" &&
            BridgePreviewState.Revision == errorRevision, "Previous visit changed the new one");
        BridgePreviewState.SetViewport(BridgePreviewState.DetailToken, "701x351", 16384);
        Check(!BridgePreviewState.AwaitingDetailSize && BridgePreviewState.DetailImage == "" &&
            BridgePreviewState.Viewport == (624, 351), "Detail failed to fit 16:9 independently of the main frame");
        BridgePreviewState.PublishDetail(BridgePreviewState.DetailToken, "fresh");
        Check(BridgePreviewState.DetailImage == "fresh" && BridgePreviewState.Image == "image", "Fresh capture missing");
        BridgePreviewState.Exit(BridgePreviewState.DetailToken);
        BridgePreviewState.ImageFailed("stale-key", "image");
        BridgePreviewState.ImageFailed(BridgePreviewState.Key, "stale-image");
        Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore + 1, "Stale image error emitted error");
        BridgePreviewState.ImageFailed(BridgePreviewState.Key, "image");
        BridgePreviewState.ImageFailed(BridgePreviewState.Key, "image");
        Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore + 2 && BridgePreviewState.Image == "",
            "Browser image failure was not logged once and cleared");
        BridgePreviewState.Clear();

        var name = "My bridge 我的桥 {0}";
        var uuid = "b11111111-2222-3333-4444-555555555555";
        BridgeRuntimeRequests.Complete("Renamed", name, uuid);
        Check(BridgeRuntimeRequests.Status == "", "Successful rename must not leave a persistent footer");
        BridgeRuntimeRequests.Complete("AssetMetadataFailed", name, uuid);
        BridgePreviewState.Select("Train", "", "style");
        BridgePreviewState.Publish(BridgePreviewState.Revision, "image-bytes", "PreviewReady");
        var requestRevision = BridgeRuntimeRequests.Revision;
        var previewRevision = BridgePreviewState.Revision;
        var resultRevision = BridgePreviewState.ResultRevision;
        var englishKeys = RuntimeUiText.ForLocale("en-US").Keys.OrderBy(x => x).ToArray();
        foreach (var locale in UiStringCatalog.LocaleIds)
        {
            Game.SceneFlow.GameManager.instance.localizationManager.activeLocaleId = locale;
            var text = UiStringCatalog.Current;
            Check(text.LocaleId == locale, "Active locale not followed");
            Check(!RuntimeUiText.Get("BridgeSelfCheckRestart").Contains(RuntimeUiText.Get("BridgeSelfCheckUnfinishedWarning")),
                "Completed self-check reminder contains unfinished warning in " + locale);
            Check(RuntimeUiText.ForLocale(locale).Keys.OrderBy(x => x).SequenceEqual(englishKeys), "Incomplete table");
            foreach (var entry in RuntimeUiText.ForLocale(locale))
            {
                Check(!string.IsNullOrWhiteSpace(entry.Value), "Blank translation");
                _ = RuntimeUiText.Format(locale, entry.Key, name, uuid, locale);
            }
            foreach (var kind in new[] { "Road", "Pedestrian", "Train", "Subway", "Tram" })
                Check(!string.IsNullOrEmpty(text.DeckKindName(kind)), "Missing network type");
            Check(text.StyleName("GoldenGate") != "GoldenGate", "Untranslated style");
            Check(text.StyleName("GoldenGateDouble") != "GoldenGateDouble", "Untranslated BXP double style");
            Check(BridgeRuntimeRequests.Status == RuntimeUiText.Get("AssetMetadataFailed", name, uuid), "Error status did not change language");
            Check(BridgeRuntimeRequests.Status.Contains(name) && !BridgeRuntimeRequests.Status.Contains(uuid),
                "UI error status must show the name without exposing UUID");
            Check(BridgePreviewState.Status == RuntimeUiText.Get("PreviewReady"), "Preview status did not change language");
            Check(BridgePreviewState.Image == "image-bytes", "Language switch discarded image");
            Check(requestRevision == BridgeRuntimeRequests.Revision && previewRevision == BridgePreviewState.Revision &&
                resultRevision == BridgePreviewState.ResultRevision, "Language switch enqueued bridge work");
            Console.WriteLine("PASS " + locale + ": actual C# tables, formatting, live status/preview translation, identity preserved");
        }
        BridgePreviewState.Publish(previewRevision - 1, "stale", "PreviewFailed");
        Check(BridgePreviewState.Image == "image-bytes", "Stale preview replaced current result");
        BridgePreviewState.Clear();
        Check(BridgePreviewState.Status == "" && BridgePreviewState.Image == "", "Preview clear failed");
        BridgePreviewState.SelectExisting(uuid);
        var savedRevision = BridgePreviewState.Revision;
        BridgePreviewState.Publish(savedRevision, "retained-image", "PreviewReady");
        Check(!BridgePreviewState.ClearExisting("b22222222-2222-2222-2222-222222222222"),
            "Another owner's delayed removal cleared the current preview");
        BridgePreviewState.ClearMissingSource(_ => throw new Exception("Existing preview read a deleted source network"));
        Check(BridgePreviewState.Revision == savedRevision && BridgePreviewState.Image == "retained-image",
            "Unrelated Road Builder removal invalidated an existing preview");
        Check(BridgePreviewState.ClearExisting(uuid) && BridgePreviewState.Selection == null, "Deleted preview remained active");
        BridgePreviewState.Select("Road", "Train", "SuspensionDouble", true);
        var recipeRevision = BridgePreviewState.Revision;
        Check(!BridgePreviewState.ClearExisting(uuid), "Deletion invalidated a creation draft");
        BridgePreviewState.ClearMissingSource(id => id == "Road" || id == "Train");
        Check(BridgePreviewState.Revision == recipeRevision, "Unrelated source changed the creation draft");
        BridgePreviewState.ClearMissingSource(id => id == "Road");
        Check(BridgePreviewState.Selection == null, "Missing lower deck left an active preview");
        BridgePreviewState.Select("Road", "", "style");
        BridgePreviewState.ClearMissingSource(id => id == "Road");
        Check(BridgePreviewState.Selection != null, "Single-deck preview required a second road");
        BridgePreviewState.ClearMissingSource(_ => false);
        Check(BridgePreviewState.Selection == null, "Missing upper deck left an active preview");
        var changed = BridgeRuntimeRequests.CatalogRevision;
        for (int i = 0; i < 20; i++) BridgeRuntimeRequests.Touch();
        Check(BridgeRuntimeRequests.CatalogRevision == changed, "Batch progress forced catalogue rebuilds");
        BridgeRuntimeRequests.Touch(catalogChanged: true);
        Check(BridgeRuntimeRequests.CatalogRevision == changed + 1, "Explicit catalogue refresh was lost");
        Console.WriteLine("PASS scoped preview invalidation and batch progress isolation");
        BridgePreviewState.Select("Road", "Train", "SuspensionDouble", true);
        var oppositeKey = BridgePreviewState.Key;
        var oppositeRevision = BridgePreviewState.Revision;
        BridgePreviewState.Select("Road", "Train", "SuspensionDouble", false);
        Check(BridgePreviewState.Key != oppositeKey && !BridgePreviewState.Selection!.LowerDeckOpposite,
            "Direction must be part of the preview recipe/key");
        BridgePreviewState.Publish(oppositeRevision, "old-opposite-preview", "PreviewReady");
        Check(BridgePreviewState.Image == "", "Opposite-direction stale image was accepted");
        BridgePreviewState.Clear();
        Check(!new BridgeRuntimeRequest().BuildAfterCreate, "Default creation must not activate placement");
        foreach (var buildAfterCreate in new[] { false, true })
        {
            BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
            {
                Action = BridgeRuntimeAction.Create,
                BuildAfterCreate = buildAfterCreate,
                DisplayName = name,
                UpperDeckId = "Train",
            }, "Creating");
            Check(BridgeRuntimeRequests.TryTake(out var request) && request != null &&
                request.Action == BridgeRuntimeAction.Create && request.BuildAfterCreate == buildAfterCreate &&
                request.DisplayName == name && request.UpperDeckId == "Train", "Creation intent changed in queue");
            BridgeRuntimeRequests.EndCreation(request!);
        }
        Check(!BridgeRuntimeRequests.TryTake(out _), "Creation queue retained a duplicate");
        foreach (var draft in new[] { "B", "Br", "Bridge" })
            BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
            {
                Action = BridgeRuntimeAction.Rename, PrefabName = uuid, DisplayName = draft
            }, "Updating");
        Check(BridgeRuntimeRequests.TryTake(out var renamed) && renamed?.DisplayName == "Bridge",
            "Typing must persist the newest name");
        Check(!BridgeRuntimeRequests.TryTake(out _), "Typing queued redundant writes");
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
        {
            Action = BridgeRuntimeAction.Rename, PrefabName = uuid, DisplayName = "Before"
        }, "Updating");
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest { Action = BridgeRuntimeAction.Activate, PrefabName = uuid }, "Updating");
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
        {
            Action = BridgeRuntimeAction.Rename, PrefabName = uuid, DisplayName = "After"
        }, "Updating");
        Check(BridgeRuntimeRequests.TryTake(out var before) && before?.DisplayName == "Before", "Rename crossed action barrier");
        Check(BridgeRuntimeRequests.TryTake(out var activate) && activate?.Action == BridgeRuntimeAction.Activate, "Build order changed");
        Check(BridgeRuntimeRequests.TryTake(out var after) && after?.DisplayName == "After", "Latest rename lost");
        foreach (BridgeRuntimeAction action in Enum.GetValues(typeof(BridgeRuntimeAction)))
            BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest { Action = action, PrefabName = uuid }, "Updating");
        BridgeRuntimeRequests.Complete("AssetMetadataFailed", name, uuid);
        BridgeRuntimeRequests.WorldChanging();
        Check(!BridgeRuntimeRequests.TryTake(out _) && BridgeRuntimeRequests.CatalogLoading &&
            BridgeRuntimeRequests.Status.Length == 0, "previous city actions or status survived preload");
        BridgeRuntimeRequests.BeginCatalogLoad(); // Stop-running is not a new world.
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest { Action = BridgeRuntimeAction.Create }, "Creating");
        BridgeRuntimeRequests.BeginCatalogLoad(worldLoaded: true);
        Check(!BridgeRuntimeRequests.TryTake(out _), "old panel callback during world load was accepted");
        BridgeRuntimeRequests.EndCatalogLoad();
        Check(!BridgeRuntimeRequests.CatalogLoading, "stale refresh kept new city loading");
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest { Action = BridgeRuntimeAction.Refresh }, "Scanning");
        Check(BridgeRuntimeRequests.TryTake(out var refresh) && refresh?.Action == BridgeRuntimeAction.Refresh,
            "the newly loaded city did not accept its first request");
        Console.WriteLine("PASS aliases, English fallback, stale-preview rejection and cleanup; no game was started.");
    }
}

// Narrow adapters for the game-owned locale accessor and nameof-only settings.
namespace Colossal.Localization
{
    internal sealed class LocalizationManager { internal string activeLocaleId = "en-US"; }
}
namespace Game.SceneFlow
{
    internal sealed class GameManager
    {
        internal static readonly GameManager instance = new();
        internal readonly Colossal.Localization.LocalizationManager localizationManager = new();
    }
}
namespace BridgeBuilder.Settings
{
    internal sealed class BridgeSetting
    {
        public void TogglePanel() { }
        public bool RemoveDevelopmentRestrictions { get; set; }
        public string RecoveryCopyLocation { get; set; } = "";
        public void OpenRecoveryCopies() { }
        public void BridgeSelfCheck() { }
        public void RemoveAllBridges() { }
        public string AllowGameplayExport = "", ArmRemoval = "", BridgeName = "", BridgeStyleId = "",
            BuildStyleOverride = "", DeckSpacing = "", EmbedIcons = "", ExportSelected = "", LowerDeckId = "",
            LowerDeckOpposite = "", OverwriteExisting = "", RemoveSelected = "", RemoveUnusedDependencies = "",
            RescanRoads = "", StatusText = "", UpperDeckId = "";
    }
}

namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static readonly TestLog Log = new();
    }
    internal sealed class TestLog
    {
        internal readonly System.Collections.Generic.List<string> Messages = new();
        internal void Warn(string message) => Messages.Add(message);
        internal void Error(string message) => Messages.Add(message);
    }
}
// Palette rendering is outside this locale/queue fixture. Keep the native value
// type boundary available without replacing the production request implementation.
namespace Game.Rendering
{
    internal struct ColorSet { }
}
namespace BridgeBuilder.Runtime
{
    internal static class BridgeAppearanceState
    {
        internal static void Clear() { }
    }
}
