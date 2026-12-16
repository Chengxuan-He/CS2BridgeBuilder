using System;
using System.Linq;
using BridgeBuilder.Settings;
using BridgeBuilder.Runtime;

// Tests only localization/state. No game binaries, geometry or persistent assets.
internal static class Program
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Main()
    {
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
        Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.All.Count == 50, "Only 50 concrete style definitions");
        foreach (var id in new[] { "Quay", "Pier", "Dam" })
        {
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.All.Count(x => x.Id == id) == 1, "One entry per category");
            Check(BridgeBuilder.Bridges.BridgeStyleDefinitions.CanList(id)
                && BridgeBuilder.Bridges.BridgeStyleDefinitions.Family(id) == "Quasi"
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
            _ = definition.Sources;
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
        BridgePreviewState.SetViewportWidth("701");
        Check(BridgePreviewState.ViewportWidth == 702 && BridgePreviewState.Revision == beforeResizeRevision, "viewport resize regenerated geometry");
        BridgePreviewState.SetViewportWidth("2147483647");
        Check(BridgePreviewState.ViewportWidth == 2048, "viewport allocation not bounded");
        BridgePreviewState.SetViewportWidth("NaN"); BridgePreviewState.SetViewportWidth("0");
        Check(BridgePreviewState.ViewportWidth == 2048, "invalid viewport changed target");
        BridgePreviewState.SetViewportWidth("1");
        Check(BridgePreviewState.ViewportWidth == 64, "viewport minimum not bounded");
        BridgePreviewState.Select("Road", "", "Suspension");
        var errorRevision = BridgePreviewState.Revision;
        var errorsBefore = BridgeBuilder.Mod.Log.Messages.Count;
        BridgePreviewState.Publish(errorRevision - 1, "", "PreviewInvalid");
        Check(BridgeBuilder.Mod.Log.Messages.Count == errorsBefore && BridgePreviewState.Loading, "Stale preview changed state or logged");
        // The operation already reported the actual cause. Publishing its translated
        // status, including a repeated callback, must not report a second failure.
        foreach (var stage in new[] { "PreviewFailed", "PreviewBuildFailed", "PreviewAssemblyFailed",
                     "RenderFailed", "RenderReadFailed", "RenderTimeout" })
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
                _ = RuntimeUiText.Format(locale, entry.Key, name, uuid);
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
