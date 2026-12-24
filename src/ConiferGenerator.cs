using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>What makes one conifer look different from another. Lengths are in blocks, shares are 0 to 1.</summary>
public sealed class ConiferForm : TreeForm
{
    /// <summary>No tree grows taller than this.</summary>
    public float MaxHeight;
    /// <summary>Trunk diameter at breast height at the typical height, and how fast it grows with height (a power).</summary>
    public float TrunkDiameter, TrunkPower = 1.5f;
    /// <summary>How much wider the foot is than the trunk at breast height, and how high the flare reaches.</summary>
    public float Flare = 1f, FlareHeight = 1f;
    /// <summary>Share of the height that is bare trunk.</summary>
    public float ClearTrunkMin, ClearTrunkMax;
    /// <summary>Widest crown radius as a share of the height.</summary>
    public float CrownRadius;
    /// <summary>How the crown narrows upwards: 1 is a straight cone, lower is rounder and blunter.</summary>
    public float CrownPower;
    /// <summary>Blocks between two rings of branches, and branches per ring for each block of crown radius.</summary>
    public float RingSpacing, BranchesPerRadius;
    /// <summary>Slope of a branch where it leaves the trunk, and how far its tip bends down (or up, if negative).</summary>
    public float Rise, Droop;
    /// <summary>Width of the flat spray of leaves along a branch, as a share of the branch's remaining length.</summary>
    public float Spray;
    /// <summary>Chance of a second layer of leaves on top of a branch: low gives clear tiers, high a dense crown.</summary>
    public float Fill;
    /// <summary>From this height on the tree gets an old tree's crown: heavy limbs with separate clumps, rounded top. 0 for never.</summary>
    public float OldFromHeight;
    /// <summary>Some of the logs hold resin, if the wood has such a log.</summary>
    public bool Resin;

    public override AddedTreeGenerator Create(ITreeGenerator source, TreeGenConfig cfg, float heightScale, float crownScale = 1f) =>
        CanUse(source, cfg) ? new ConiferGenerator(this, source, cfg, heightScale, crownScale) : null;
}

/// <summary>
/// Grows the conifers the mod adds (see <see cref="NewTrees"/>): a straight trunk that narrows upwards,
/// under rings of branches whose length follows the crown's outline. Each branch is a line of branchy
/// leaves with a flat spray of leaves around it. Old giant sequoias get heavy limbs with clumps instead.
/// </summary>
public class ConiferGenerator : AddedTreeGenerator
{
    private readonly ConiferForm form;

    internal ConiferGenerator(ConiferForm form, ITreeGenerator source, TreeGenConfig cfg, float heightScale, float crownScale)
        : base(source, cfg, heightScale, crownScale)
    {
        this.form = form;
    }

    protected override bool PlacesOtherLogs => form.Resin;

    internal override Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand)
    {
        float U(float a, float b) => a + (b - a) * rand.NextFloat();
        var v = new Voxels();

        float H = GameMath.Clamp(form.TypicalHeight * size * heightScale, 6f, form.MaxHeight * Math.Max(1f, heightScale));
        bool old = form.OldFromHeight > 0 && H >= form.OldFromHeight * heightScale;
        // 0 where a tree starts to look old, 1 at the typical height.
        float age = old ? GameMath.Clamp((H / heightScale - form.OldFromHeight) / (form.TypicalHeight - form.OldFromHeight), 0f, 1f) : 0f;

        // Young conifers keep their branches almost to the ground.
        float clear = U(form.ClearTrunkMin, form.ClearTrunkMax) * GameMath.Clamp(H / heightScale / form.TypicalHeight, 0.2f, 1f);
        if (form.OldFromHeight > 0) clear *= 0.45f + 0.55f * age;
        float crownBase = Math.Max(2f, H * clear);
        float R = Math.Max(1.6f, H * form.CrownRadius * crownScale * U(0.88f, 1.12f));
        float power = old ? GameMath.Lerp(form.CrownPower, 0.4f, age) : form.CrownPower;

        // Trunk: discs of logs. Barely narrower up to the crown, then down to one block at the top.
        float diameter = form.TrunkDiameter * (float)Math.Pow(H / form.TypicalHeight, form.TrunkPower);
        double c = diameter < 1.5f || diameter >= 2.5f && (int)Math.Round(diameter) % 2 == 1 ? 0.5 : 1.0;
        int logTop = (int)H - 2;
        double TrunkRadius(double y)
        {
            double d = y < crownBase ? diameter * (1 - 0.2 * y / crownBase) : diameter * 0.8 * Math.Pow(Math.Max(0, 1 - (y - crownBase) / (H - crownBase)), 0.8);
            if (diameter > 2) d *= 1 + (form.Flare - 1) * Math.Exp(-y / form.FlareHeight);
            return d / 2;
        }
        // 2x2 trunks stay 2x2 up into the crown instead of stopping at the foot.
        bool wide = diameter >= 1.5f;
        float ribs = U(0, GameMath.TWOPI);
        for (int y = 0; y <= logTop; y++)
        {
            double r = TrunkRadius(y);
            if (!wide || r < 0.6) { v.Put(c - 0.5, y, c - 0.5, Log); continue; }
            if (r < 1.25)
            {
                for (int dx = 0; dx < 2; dx++) for (int dz = 0; dz < 2; dz++) v.Put(c - 1 + dx + 0.5, y, c - 1 + dz + 0.5, Log);
                continue;
            }
            int ri = (int)Math.Ceiling(r) + 1;
            for (int x = -ri; x <= ri; x++)
                for (int z = -ri; z <= ri; z++)
                {
                    double px = x + 0.5 - c, pz = z + 0.5 - c;
                    // The flared foot is ribbed, not round.
                    double rib = 1 + 0.12 * Math.Exp(-y / form.FlareHeight) * Math.Sin(5 * Math.Atan2(pz, px) + ribs);
                    if (px * px + pz * pz <= r * r * rib * rib) v.Put(x + 0.5, y, z + 0.5, Log);
                }
        }
        SlimLimbs limbs = null;
        if (HasSlimBranches)
        {
            limbs = new SlimLimbs(1f);
            limbs.AddTrunk(v.Blocks.Keys);
            limbs.Add(new List<Vec3d> { new(c - 0.5, logTop + 0.5, c - 0.5), new(c - 0.5, logTop + 1.5, c - 0.5) }, 6, 6);
        }
        else v.Put(c - 0.5, logTop + 1, c - 0.5, Branchy);
        v.Put(c - 0.5, logTop + 2, c - 0.5, Leaf);

        // The crown's radius at height y: a little narrower at the bottom, widest low down, then narrowing.
        double Radius(double y)
        {
            double t = GameMath.Clamp((y - crownBase) / (H - crownBase), 0, 1);
            double shape = Math.Pow(1 - t, power) * Math.Min(1, 0.55 + 2.5 * t);
            // The axe only follows a tree outwards twice as far as it is above the cut, so low branches stay short.
            return Math.Min(R * shape, 1.2 * y);
        }

        double az = U(0, GameMath.TWOPI);
        if (old) OldCrown();
        else
        {
            for (double y = crownBase; y < H - 1; y += form.RingSpacing * U(0.8f, 1.2f))
            {
                double r = Radius(y);
                int n = Math.Max(3, (int)Math.Round(r * form.BranchesPerRadius));
                az += U(0.3f, 0.9f);
                for (int i = 0; i < n; i++) Branch(y + U(-0.8f, 0.8f), az + i * GameMath.TWOPI / n + U(-0.25f, 0.25f), Math.Max(1, r * U(0.75f, 1.12f)));
            }
        }
        limbs?.PutInto(v.Blocks, Slim);
        return v.Blocks;

        // One branch: branchy leaves along its line, with a flat spray of leaves that narrows to the tip.
        void Branch(double y, double a, double len)
        {
            double cos = Math.Cos(a), sin = Math.Sin(a), from = Math.Max(0.5, TrunkRadius(y));
            double end = from + len;
            var path = new List<Vec3d> { new(c + cos * Math.Max(0, from - 0.7), y, c + sin * Math.Max(0, from - 0.7)) };
            for (double d = from; d <= end; d += 0.5)
            {
                double s = (d - from) / len;
                double by = y + form.Rise * (d - from) - form.Droop * len * s * s;
                double px = c + cos * d, pz = c + sin * d;
                if (limbs == null) { if (s < 0.75) v.Put(px, by, pz, Branchy); }
                else if (s < 0.65) path.Add(new Vec3d(px, by, pz));
                double w = Math.Max(s > 0.9 ? 0 : 1, (1 - s) * len * form.Spray);
                if (s < 0.2) w = Math.Min(w, 1);
                for (double o = -w; o <= w; o += 0.5)
                {
                    v.Put(px - sin * o, by, pz + cos * o, Leaf);
                    if (Math.Abs(o) <= w * 0.6 && rand.NextFloat() < form.Fill * 0.5f) v.Put(px - sin * o, by + 1, pz + cos * o, Leaf);
                }
            }
            if (len > 1.5) limbs?.Add(path);
        }

        // An old giant sequoia: a few heavy limbs at uneven heights that turn up at the end, each with
        // clumps of leaves, so the trunk shows between them, under a rounded top.
        void OldCrown()
        {
            for (double y = crownBase; y < H - 3; y += form.RingSpacing * U(0.3f, 0.65f))
            {
                double r = Radius(y);
                az += 2.4 + U(-0.5f, 0.5f); // golden angle: limbs spread evenly around the trunk
                double from = Math.Max(0.5, TrunkRadius(y)), len = Math.Max(1.5, r * U(0.6f, 1.1f) - from * 0.5);
                double cos = Math.Cos(az), sin = Math.Sin(az), turn = U(-0.35f, 0.35f);
                double thick = len > 4 ? 0.55 : 0;
                Vec3d last = new Vec3d(c + cos * Math.Max(0, from - 0.7), y, c + sin * Math.Max(0, from - 0.7));
                int steps = Math.Max(2, (int)len);
                var path = new List<Vec3d> { last };
                for (int i = 1; i <= steps; i++)
                {
                    double s = (double)i / steps, d = from + len * s, b = turn * s;
                    double by = y + len * (-0.15 * s + 0.45 * s * s);
                    var p = new Vec3d(c + Math.Cos(az + b) * d, by, c + Math.Sin(az + b) * d);
                    if (limbs == null) v.Line(last, p, s <= thick ? Log : Branchy);
                    path.Add(p);
                    last = p;
                    if (s > 0.35 && (i % 2 == 0 || i == steps)) Clump(p, GameMath.Clamp(len * 0.3, 1.5, 2.7) * U(0.8f, 1.15f));
                }
                limbs?.Add(path, 12, 6);
            }
            // The rounded top.
            for (int i = 0; i < 5; i++)
            {
                double a = i * GameMath.TWOPI / 5 + U(0, 1), d = U(0.5f, 2f);
                var p = new Vec3d(c + Math.Cos(a) * d, H - U(2f, 5f), c + Math.Sin(a) * d);
                if (limbs == null) v.Line(new Vec3d(c, p.Y - 1, c), p, Branchy);
                else limbs.Add(new List<Vec3d> { new(c - 0.5, Math.Min(p.Y - 1, logTop + 0.5), c - 0.5), p });
                Clump(p, U(1.5f, 2.2f));
            }
        }

        void Clump(Vec3d p, double rc)
        {
            double ry = Math.Max(1, rc * 0.75);
            int ri = (int)Math.Ceiling(rc);
            for (int dx = -ri; dx <= ri; dx++)
                for (int dy = -ri; dy <= ri; dy++)
                    for (int dz = -ri; dz <= ri; dz++)
                    {
                        double q = (dx * dx + dz * dz) / (rc * rc) + dy * dy / (ry * ry);
                        if (q > 1 || rand.NextFloat() < q * 0.4) continue;
                        v.Put(p.X + dx, p.Y + dy, p.Z + dz, Leaf);
                    }
        }
    }
}
