using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Makes trees taller by lowering their trunk widthloss after the game loads its tree generators.
/// Trunk height is roughly (size * sizeMultiplier) / widthloss, so dividing widthloss by a factor
/// multiplies trunk height by that factor while branch lengths, and so crown width, stay close to vanilla.
/// Works on every generator loaded from worldgen/treegen/*.json, including ones other mods add.
/// </summary>
public class RealisticTreeHeightsModSystem : ModSystem
{
    public const string ConfigFile = "realistictreeheights.json";

    private static ICoreServerAPI sapi;
    private static ILogger log;
    private static TreeHeightConfig config;
    private static Dictionary<string, float> factors;
    private static readonly ConditionalWeakTable<TreeGenConfig, object> scaled = new();
    private static readonly FieldInfo configField = AccessTools.Field(typeof(TreeGen), "config");

    private Harmony harmony;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        log = api.Logger;
        config = LoadConfig(api);
        if (!config.Enabled)
        {
            api.Logger.Notification("[RealisticTreeHeights] Disabled in config, trees are left as they are.");
            return;
        }
        if (configField == null)
        {
            api.Logger.Error("[RealisticTreeHeights] TreeGen.config not found; this game version is not supported. Trees are left as they are.");
            return;
        }

        // Normalise keys: "englishoak" and "game:englishoak" are the same generator.
        factors = new Dictionary<string, float>();
        foreach (var kv in Defaults.Factors) factors[new AssetLocation(kv.Key).ToString()] = kv.Value;
        foreach (var kv in config.Generators) factors[new AssetLocation(kv.Key).ToString()] = kv.Value;

        // The game (re)builds its tree generators in TreeGeneratorsUtil.LoadTreeGenerators: at worldgen
        // start, and on /wgen treegen reload. Scale right after every call.
        harmony = new Harmony(Mod.Info.ModID);
        harmony.Patch(AccessTools.Method(typeof(TreeGeneratorsUtil), nameof(TreeGeneratorsUtil.LoadTreeGenerators)),
            postfix: new HarmonyMethod(typeof(RealisticTreeHeightsModSystem), nameof(AfterLoadTreeGenerators)));

        // Catch generators that other mods register on their own, after vanilla loading.
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, AfterLoadTreeGenerators);
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(harmony.Id);
        sapi = null;
        log = null;
        config = null;
        factors = null;
    }

    private static void AfterLoadTreeGenerators()
    {
        try { ScaleAll(); }
        catch (Exception e) { log?.Error("[RealisticTreeHeights] Failed to scale trees: {0}", e); }
    }

    private static void ScaleAll()
    {
        if (sapi == null || factors == null) return;
        int count = 0;
        foreach (var kv in sapi.World.TreeGenerators)
        {
            if (kv.Value is not TreeGen gen) continue; // custom generator classes (ferns, bamboo, ...) are not JSON-driven
            if (configField.GetValue(gen) is not TreeGenConfig cfg) continue;
            if (scaled.TryGetValue(cfg, out _)) continue;
            scaled.Add(cfg, null);
            if (Scale(kv.Key, cfg)) count++;
        }
        if (count > 0) log.Notification("[RealisticTreeHeights] Scaled {0} tree generators.", count);
    }

    internal static bool Scale(AssetLocation code, TreeGenConfig cfg)
    {
        if (cfg.trunks == null || cfg.trunks.Length == 0) return false;
        string key = code.ToString();

        float factor;
        string reason;
        if (factors.TryGetValue(key, out factor))
        {
            reason = "configured";
            if (Math.Abs(factor - 1f) < 0.001f) return false; // 1.0 means "leave this tree alone"
            if (config.CompensateForOtherTreeMods && Defaults.Vanilla.TryGetValue(key, out var van))
            {
                // Height ~ sizeMultiplier / trunk widthloss. If another mod changed either one, aim for
                // the same final height as on an unmodified vanilla tree.
                float curLoss = TrunkLoss(cfg.trunks[0]);
                float relNow = cfg.sizeMultiplier / curLoss;
                float relVan = van.SizeMultiplier / van.TrunkWidthLoss;
                if (curLoss > 0 && relNow > 0 && Math.Abs(relNow / relVan - 1f) > 0.02f)
                {
                    factor *= relVan / relNow;
                    reason = "configured, adjusted for another tree mod";
                }
            }
        }
        else
        {
            if (cfg.sizeMultiplier < config.UnknownMinSizeMultiplier)
            {
                if (config.LogChanges) log.Notification("[RealisticTreeHeights] {0}: left alone (shrub-sized, sizeMultiplier {1})", key, cfg.sizeMultiplier);
                return false;
            }
            factor = config.UnknownGeneratorFactor;
            reason = "unknown generator, default factor";
        }

        factor *= config.GlobalMultiplier;
        factor = GameMath.Clamp(factor, 0.1f, 20f);
        if (Math.Abs(factor - 1f) < 0.001f) return false;

        // A widthlossCurve below 1 shrinks the loss step by step near the top of the trunk. With a
        // smaller widthloss such a trunk may never run out of width and grows to the engine's 5000-block
        // cap. So those trunks get widthlossCurve 1 and a plain widthloss that gives the same trunk length
        // at a typical size, and are then scaled like the rest.
        float lossDivisor = factor;
        bool curved = false;
        foreach (var trunk in cfg.trunks) curved |= trunk.widthlossCurve < 1f;
        if (curved)
        {
            var t0 = cfg.trunks[0];
            float loss = TrunkLoss(t0);
            float cw0 = 0.6f * cfg.sizeMultiplier * t0.widthMultiplier + cfg.sizeVar.avg;
            int steps = TrunkSteps(cw0, loss, t0.widthlossCurve, Math.Max(0f, t0.dieAt.avg));
            if (steps >= 5000 || cw0 <= 0)
            {
                log.Warning("[RealisticTreeHeights] {0}: trunk uses widthlossCurve and can't be scaled safely, left alone.", key);
                return false;
            }
            lossDivisor = factor / ((cw0 / steps) / loss);
            foreach (var trunk in cfg.trunks) trunk.widthlossCurve = 1f;
        }

        // Only trunks[0]'s widthloss drives every trunk in the engine, but scale them all so the
        // values stay consistent for any code that reads them.
        foreach (var trunk in cfg.trunks)
        {
            trunk.widthloss /= lossDivisor;
            if (trunk.randomWidthLoss != null)
            {
                var r = trunk.randomWidthLoss; // may be shared with an inherited trunk: replace, don't edit
                trunk.randomWidthLoss = new NatFloat(r.avg / lossDivisor, r.var / lossDivisor, r.dist) { offset = r.offset / lossDivisor };
            }
        }

        if (config.LogChanges)
            log.Notification("[RealisticTreeHeights] {0}: height x{1:0.##} ({2}{3})", key, factor, reason, curved ? ", widthlossCurve set to 1" : "");
        return true;
    }

    private static float TrunkLoss(TreeGenTrunk t) => t.randomWidthLoss != null ? t.randomWidthLoss.avg : t.widthloss;

    /// <summary>Trunk length in blocks for a straight trunk, following TreeGen.growBranch's width loop.</summary>
    private static int TrunkSteps(float width, float loss, float curve, float dieAt)
    {
        int n = 0;
        while (width > 0 && n < 5000)
        {
            n++;
            width -= loss;
            if (curve + width / 20f < 1f) loss *= curve + width / 20f;
            if (width < dieAt) break;
        }
        return n;
    }

    private static TreeHeightConfig LoadConfig(ICoreServerAPI api)
    {
        TreeHeightConfig cfg = null;
        try { cfg = api.LoadModConfig<TreeHeightConfig>(ConfigFile); }
        catch (Exception e) { api.Logger.Error("[RealisticTreeHeights] Could not read ModConfig/{0}, using defaults: {1}", ConfigFile, e.Message); return new TreeHeightConfig(); }
        if (cfg == null)
        {
            cfg = new TreeHeightConfig();
            api.StoreModConfig(cfg, ConfigFile);
        }
        cfg.Generators ??= new Dictionary<string, float>();
        return cfg;
    }
}
