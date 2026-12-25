using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>What makes one mangrove look different from another. Lengths are in blocks, shares are 0 to 1.</summary>
public sealed class MangroveForm : TreeForm
{
    /// <summary>No tree grows taller than this.</summary>
    public float MaxHeight;
    /// <summary>Arching prop roots around the trunk (red mangrove).</summary>
    public bool PropRoots;
    /// <summary>Where the crown starts, and where the lowest limbs leave the trunk, as a share of the height.</summary>
    public float CrownBase, LimbBase;
    /// <summary>Crown radius as a share of the height.</summary>
    public float CrownRadius;

    public override AddedTreeGenerator Create(ITreeGenerator source, TreeGenConfig cfg, float heightScale, float crownScale = 1f) =>
        CanUse(source, cfg) ? new MangroveGenerator(this, source, cfg, heightScale, crownScale) : null;
}

/// <summary>
/// Grows the mangroves the mod adds (see <see cref="NewTrees"/>): a short, slightly crooked trunk under an uneven,
/// rounded crown of leaf clumps on rising limbs. The red mangrove stands on prop roots that arch out from the
/// trunk above the water and come down around it. In water the tree is raised by the water's depth, so roots
/// and crown keep their height above the surface, and roots reach down to the bottom where it slopes away.
/// Sand and gravel around the foot turn to mud.
/// </summary>
public class MangroveGenerator : AddedTreeGenerator
{
    private const int MaxWaterDepth = 5, MaxRootDepth = 4;

    private readonly MangroveForm form;
    private int mudId = -1;

    internal MangroveGenerator(MangroveForm form, ITreeGenerator source, TreeGenConfig cfg, float heightScale, float crownScale)
        : base(source, cfg, heightScale, crownScale)
    {
        this.form = form;
    }

    protected override bool LogsReplacePlants => true;

    internal override Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand) => Shape(size, rand, 0);

    protected override Dictionary<(int x, int y, int z), int> ShapeAt(IBlockAccessor ba, BlockPos pos, float size, IRandom rand)
    {
        int water = 0;
        var p = pos.Copy();
        while (water < MaxWaterDepth)
        {
            p.Up();
            if (ba.GetBlock(p, BlockLayersAccess.Fluid)?.IsLiquid() != true) break;
            water++;
        }
        return Shape(size, rand, water);
    }

    /// <param name="water">Blocks of water over the ground the tree stands on.</param>
    internal Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand, int water)
    {
        float U(float a, float b) => a + (b - a) * rand.NextFloat();
        var v = new Voxels();

        float H = GameMath.Clamp(form.TypicalHeight * size * heightScale, 4f, form.MaxHeight * Math.Max(1f, heightScale));
        float R = Math.Max(1.8f, H * form.CrownRadius * crownScale * U(0.88f, 1.12f));
        double crownBase = water + H * form.CrownBase, top = water + H;

        // Trunk: one block thick, leaning a little and bending back.
        double lean = U(0, 0.12f) * H, leanTo = U(0, GameMath.TWOPI);
        Vec3d Trunk(double y)
        {
            double s = GameMath.Clamp((y - water) / H, 0, 1), d = lean * Math.Sin(s * Math.PI * 0.75);
            return new Vec3d(0.5 + Math.Cos(leanTo) * d, y, 0.5 + Math.Sin(leanTo) * d);
        }
        double trunkTop = top - Math.Max(1.5, H * 0.18);
        for (double y = 0; y < trunkTop; y++) v.Line(Trunk(y), Trunk(Math.Min(trunkTop, y + 1)), Log);

        SlimLimbs limbs = null;
        if (HasSlimBranches)
        {
            limbs = new SlimLimbs(1f);
            limbs.AddTrunk(v.Blocks.Keys);
        }
        if (form.PropRoots) Roots();
        Crown();
        limbs?.PutInto(v.Blocks, Slim);
        return v.Blocks;

        // Quarter arches: level where they leave the trunk, upright where they reach the ground. Low ones land
        // close to the trunk and high ones further out, so the trunk stands in a cage with gaps.
        void Roots()
        {
            int n = 3 + (int)Math.Round(H * 0.22);
            double az = U(0, GameMath.TWOPI), highest = GameMath.Clamp(H * 0.32, 1.8, 5.5);
            for (int i = 0; i < n; i++)
            {
                az += 2.4 + U(-0.3f, 0.3f); // golden angle: spreads them evenly around the trunk
                double above = highest * (0.5 + 0.5 * (i + 0.5) / n) * U(0.9f, 1.1f);
                double from = water + above, reach = 1.2 + above * U(0.7f, 1f) + water * 0.35;
                Vec3d foot = Arch(Trunk(from), az, from, reach);
                // Some roots send a second arch out from halfway down.
                if (H > 8 && rand.NextFloat() < 0.3f)
                {
                    double x = foot.X - Math.Cos(az) * reach * 0.13, z = foot.Z - Math.Sin(az) * reach * 0.13;
                    Arch(new Vec3d(x, 0, z), az + U(-0.6f, 0.6f), from * 0.5, U(1.2f, 2f));
                }
            }
        }

        Vec3d Arch(Vec3d start, double az, double height, double reach)
        {
            const int steps = 12;
            Vec3d last = null;
            for (int i = 0; i <= steps; i++)
            {
                double t = Math.PI / 2 * i / steps;
                var p = new Vec3d(start.X + Math.Cos(az) * reach * Math.Sin(t), Math.Max(0, height * Math.Cos(t)), start.Z + Math.Sin(az) * reach * Math.Sin(t));
                if (last != null) v.Line(last, p, Log);
                last = p;
            }
            return last;
        }

        // Limbs rise from the trunk to a rounded crown and carry clumps of leaves near their ends.
        void Crown()
        {
            int n = 5 + (int)Math.Round(R * 1.6);
            double az = U(0, GameMath.TWOPI), limbBase = water + H * form.LimbBase;
            for (int i = 0; i < n; i++)
            {
                double s = (i + U(0.1f, 0.9f)) / n;
                az += 2.4 + U(-0.4f, 0.4f);
                double from = GameMath.Lerp(limbBase, trunkTop - 0.5, s * 0.9);
                // Aims at a point inside a dome: far out low down, close to the trunk near the top.
                double y = GameMath.Lerp(crownBase + 1, top - 1.5, s), q = Math.Max(0, 1.5 * (y - crownBase) / (top - crownBase) - 0.5);
                double d = Math.Max(0.8, (R - 1.3) * Math.Sqrt(Math.Max(0.05, 1 - q * q)) * U(0.7f, 1.05f));
                y = Math.Max(y, from + 0.3 * d);
                var a = Trunk(from);
                var axis = Trunk(y);
                var b = new Vec3d(axis.X + Math.Cos(az) * d, y, axis.Z + Math.Sin(az) * d);
                var mid = new Vec3d(a.X + (b.X - a.X) * 0.55, a.Y + (b.Y - a.Y) * 0.45, a.Z + (b.Z - a.Z) * 0.55);
                if (limbs != null) limbs.Add(new List<Vec3d> { a, mid, b });
                else
                {
                    v.Line(a, mid, d > 2.2 ? Log : Branchy);
                    v.Line(mid, b, Branchy);
                }
                double rc = GameMath.Clamp(R * 0.48, 1.5, 3) * U(0.85f, 1.15f);
                Clump(b, rc);
                if (d > 2.5) Clump(new Vec3d(mid.X, mid.Y + 0.8, mid.Z), rc * 0.8);
            }
            var tip = Trunk(trunkTop);
            var end = new Vec3d(tip.X, top - 1.2, tip.Z);
            if (limbs != null) limbs.Add(new List<Vec3d> { tip, end });
            else v.Line(tip, end, Branchy);
            Clump(end, GameMath.Clamp(R * 0.45, 1.3, 2.4));
        }

        void Clump(Vec3d p, double rc)
        {
            double ry = Math.Max(1, rc * 0.65);
            int ri = (int)Math.Ceiling(rc);
            for (int dx = -ri; dx <= ri; dx++)
                for (int dy = -ri; dy <= ri; dy++)
                    for (int dz = -ri; dz <= ri; dz++)
                    {
                        double q = (dx * dx + dz * dz) / (rc * rc) + dy * dy / (ry * ry);
                        double y = p.Y + dy;
                        if (q > 1 || y > top || y < water + 1 || rand.NextFloat() < q * 0.25) continue;
                        v.Put(p.X + dx, y, p.Z + dz, Leaf);
                    }
        }
    }

    /// <summary>Carries roots down to ground that slopes away, and turns sand and gravel at and under the water line into mud.</summary>
    protected override void AfterPlacing(IBlockAccessor ba, BlockPos pos, Dictionary<(int x, int y, int z), int> blocks, IRandom rand)
    {
        if (mudId < 0) mudId = ba.GetBlock(new AssetLocation("game", "muddygravel"))?.Id ?? 0;
        var p = new BlockPos(pos.dimension);
        var feet = new List<(int x, int z)>();
        foreach (var kv in blocks)
        {
            if (kv.Value != Log || kv.Key.y != 0) continue;
            feet.Add((kv.Key.x, kv.Key.z));
            p.Set(pos.X + kv.Key.x, pos.Y + 1, pos.Z + kv.Key.z);
            if (ba.GetBlockId(p) != logId) continue; // the foot is inside a slope
            for (int i = 0; i < MaxRootDepth; i++)
            {
                p.Down();
                if (p.Y <= 0 || !CanPlace(ba, p, true)) break;
                ba.SetBlock(logId, p);
            }
        }
        if (mudId <= 0) return;
        var done = new HashSet<(int x, int z)>();
        foreach (var (fx, fz) in feet)
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                {
                    int far = dx * dx + dz * dz;
                    if (far > 5 || !done.Add((fx + dx, fz + dz)) || far > 1 && rand.NextFloat() < 0.35f) continue;
                    Muddy(ba, p.Set(pos.X + fx + dx, Math.Min(pos.Y + 3, TerraGenConfig.seaLevel), pos.Z + fz + dz), pos.Y - MaxRootDepth);
                }
    }

    private void Muddy(IBlockAccessor ba, BlockPos p, int lowest)
    {
        for (; p.Y > Math.Max(0, lowest); p.Down())
        {
            var b = ba.GetBlock(p, BlockLayersAccess.Solid);
            if (b == null) return;
            if (b.Id == 0 || b.Replaceable >= 6000 || b.BlockMaterial is EnumBlockMaterial.Wood or EnumBlockMaterial.Leaves or EnumBlockMaterial.Plant) continue;
            if (b.BlockMaterial is EnumBlockMaterial.Sand or EnumBlockMaterial.Gravel) ba.SetBlock(mudId, p);
            return;
        }
    }
}
