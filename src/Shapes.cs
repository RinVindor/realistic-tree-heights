using System;
using System.Collections.Generic;
using Vintagestory.API.MathTools;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Shape changes for generators whose vanilla structure doesn't survive being made taller. Scaling
/// alone only stretches the parts a tree already has; some trees need their branching changed to look
/// like the real species at real size. Applied with <see cref="TreeHeightConfig.RealisticShapes"/>.
/// </summary>
internal static class Shapes
{
    /// <summary>Runs after the height change and before widths, so trunk columns copy the new trunk.</summary>
    private static readonly Dictionary<string, Action<TreeGenConfig>> BeforeWidths = new()
    {
        ["game:willow"] = WillowStructure,
    };

    /// <summary>Runs after widths, with the crown factor that was applied (1 if none).</summary>
    private static readonly Dictionary<string, Action<TreeGenConfig, float>> AfterWidths = new()
    {
        ["game:willow"] = WillowCurtains,
    };

    public static bool ApplyBeforeWidths(string key, TreeGenConfig cfg)
    {
        if (!BeforeWidths.TryGetValue(key, out var f) || !Fits(key, cfg)) return false;
        f(cfg);
        return true;
    }

    public static void ApplyAfterWidths(string key, TreeGenConfig cfg, float crown)
    {
        if (AfterWidths.TryGetValue(key, out var f) && Fits(key, cfg)) f(cfg, crown);
    }

    /// <summary>Only reshape a tree that still has the vanilla layout the shape was made for.</summary>
    private static bool Fits(string key, TreeGenConfig cfg) => key switch
    {
        "game:willow" => cfg.trunks?.Length >= 1 && cfg.branches?.Length == 2,
        _ => false,
    };

    // Willow (1.23). Vanilla grows four trunks up to half their length, then spends the whole trunk on one
    // ring of ten or more level limbs, each of which drops a curtain of hanging leaves. Made taller, that
    // is a bare pole with a flat umbrella on top. A real weeping willow has a short trunk (2-4 m) that
    // forks into ascending limbs, which arch outwards into a broad dome as wide as the tree is tall, with
    // hanging branchlets from the whole dome. So:
    //  - the trunks branch from 45% of their length (vanilla 50%, on a much shorter trunk: factor 1.5),
    //    and keep going as leaders, a few limbs at a time, instead of ending in one ring;
    //  - limbs start out rising (about 30 degrees from vertical) and bend outwards along their length;
    //  - the hanging branchlets start a third of the way out each limb and are longest towards the
    //    outside, so the trunk stays visible under a domed crown instead of a solid leaf wall.
    private static void WillowStructure(TreeGenConfig cfg)
    {
        foreach (var t in cfg.trunks)
        {
            t.branchStart = NatFloat.createUniform(0.45f, t.branchStart?.var ?? 0.05f);
            t.branchSpacing = NatFloat.createUniform(0.12f, 0f);
            t.branchQuantity = NatFloat.createUniform(3f, 0f);
            t.branchQuantityEvolve = EvolvingNatFloat.NoValueSet;
            t.branchWidthLossMul = 0.9f;
            t.branchWidthMultiplier = NatFloat.createUniform(1f, 0f);
            t.branchVerticalAngle = NatFloat.createUniform(0.55f, t.branchVerticalAngle?.var ?? 0.1f);
        }
        var limb = cfg.branches[0];
        limb.angleVertEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, 1.1f);
        limb.branchStart = NatFloat.createUniform(0.3f, limb.branchStart?.var ?? 0.1f);
        limb.branchWidthMultiplier = NatFloat.createUniform(0.3f, 0f);
        limb.branchWidthMultiplierEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, 3f);
    }

    /// <summary>Real willow curtains: 1.3 times vanilla length, whatever the crown factor did to the limbs.</summary>
    private const float WillowCurtainLength = 1.3f;

    private static void WillowCurtains(TreeGenConfig cfg, float crown)
    {
        var hanging = cfg.branches[1];
        float k = crown / WillowCurtainLength;
        hanging.widthloss *= k;
        if (hanging.randomWidthLoss != null)
        {
            var r = hanging.randomWidthLoss; // may be shared with an inherited branch: replace, don't edit
            hanging.randomWidthLoss = new NatFloat(r.avg * k, r.var * k, r.dist) { offset = r.offset * k };
        }
    }
}
