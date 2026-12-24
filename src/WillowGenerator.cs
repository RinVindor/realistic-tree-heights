using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Grows a weeping willow in the real species' form, in place of the game's willow generator. The game's
/// TreeGen grows straight limbs that turn at a fixed rate, so it can't make limbs that rise and arch over,
/// or a rounded crown. This one builds the tree from its parts directly:
/// - a short trunk (20-28% of the height), 2x2 from 15 m;
/// - 3 to 6 limbs, each a curve from the top of the trunk up under a domed crown, logs for their thick
///   first part, plus a leader into the middle of the dome, and each limb carrying on outwards just under
///   the crown's surface;
/// - the crown: leaves spread through the top 1.6 m of a dome (half an ellipsoid), with twigs back to the
///   nearest limb;
/// - hanging curtains from the outer 70% of the crown, longer towards the edge, where they reach close to
///   the ground, so the trunk stays visible under the crown.
/// Sizes follow the game's size roll: the typical willow is about 14 m tall with a crown 14 to 17 m wide.
/// Blocks come from the willow's own treegen file: logs, leaves, and the branchy leaves the game uses
/// on top of a willow crown.
/// </summary>
public class WillowGenerator : OwnTreeGenerator
{
    /// <summary>Height in blocks of a tree at the median worldgen size.</summary>
    public const float TypicalHeight = 14f;
    private static readonly float TypicalSize = Defaults.TypicalSizes["game:willow"] * Defaults.Vanilla["game:willow"].SizeMultiplier;

    /// <summary>Null if the game's willow can't be read (another mod's generator, or a renamed field).</summary>
    public static WillowGenerator TryCreate(ITreeGenerator original, TreeGenConfig cfg, float heightScale, float crownScale = 1f, int[] branchIds = null)
    {
        if (original is not TreeGen || cfg?.treeBlocks == null) return null;
        var b = cfg.treeBlocks;
        // 1.22.x has no topLeavesBlockId, and no willow either; use branchy leaves where it is missing.
        int top = typeof(TreeGenBlocks).GetField("topLeavesBlockId")?.GetValue(b) is int t && t > 0 ? t : b.leavesBranchyBlockId;
        if (b.logBlockId <= 0 || b.leavesBlockId <= 0 || top <= 0) return null;
        return new WillowGenerator(cfg, ForestFloorOf(original), heightScale, crownScale, b.logBlockId, b.leavesBlockId, top) { branchIds = branchIds };
    }

    /// <param name="topLeavesId">The branchy leaves the game puts on top of a willow crown.</param>
    public WillowGenerator(TreeGenConfig config, ForestFloorSystem forestFloor, float heightScale, float crownScale, int logId, int leavesId, int topLeavesId)
        : base(config, forestFloor, heightScale, crownScale, logId, leavesId, topLeavesId) { }

    /// <summary>Block offsets from the base (y 0 = first block above the ground) and their kind.</summary>
    internal override Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand)
    {
        float U(float a, float b) => a + (b - a) * rand.NextFloat();
        var v = new Voxels();
        void Put(double x, double y, double z, int b) => v.Put(x, y, z, b);
        void Line(Vec3d a, Vec3d b, int bid) => v.Line(a, b, bid, 0.4);

        float H = GameMath.Clamp(TypicalHeight * size / TypicalSize * heightScale, 5f, 30f);
        int Ht = Math.Max(2, (int)Math.Round(H * U(0.2f, 0.28f)));
        float R = H * U(0.5f, 0.6f) * crownScale;
        bool wide = H >= 15;

        // Trunk, leaning a little.
        float lx = U(-0.06f, 0.06f), lz = U(-0.06f, 0.06f);
        for (int y = 0; y <= Ht; y++)
        {
            Put(lx * y, y, lz * y, Log);
            if (wide && y < Ht) { Put(lx * y + 1, y, lz * y, Log); Put(lx * y, y, lz * y + 1, Log); Put(lx * y + 1, y, lz * y + 1, Log); }
        }
        SlimLimbs limbs = null;
        if (HasSlimBranches)
        {
            limbs = new SlimLimbs(GameMath.Clamp(H / 12f, 0.5f, 1f));
            limbs.AddTrunk(v.Blocks.Keys);
        }
        float c = wide ? 1f : 0.5f;
        var T = new Vec3d(lx * Ht + c, Ht + 0.5, lz * Ht + c);

        // The crown: half an ellipsoid over the trunk.
        double cy = Ht + (H - Ht) * 0.42, Rv = H - cy;
        double Surface(double r) => cy + Rv * Math.Sqrt(Math.Max(0, 1 - (r / R) * (r / R)));

        // Limbs: curves from the top of the trunk to just under the crown, then along it, outwards.
        var limbPts = new List<Vec3d>();
        int n = 3 + rand.NextInt(3) + (H > 16 ? 1 : 0);
        float az0 = U(0, GameMath.TWOPI);
        float logShare = 0.3f + 0.3f * GameMath.Clamp((H - 6) / 14f, 0, 1);
        for (int i = 0; i <= n; i++)
        {
            float az, r;
            if (i < n) { az = az0 + i * GameMath.TWOPI / n + U(-0.35f, 0.35f); r = R * U(0.45f, 0.7f); }
            else { az = U(0, GameMath.TWOPI); r = R * U(0, 0.15f); } // the leader
            var A = new Vec3d(T.X + r * Math.Cos(az), Surface(r) - U(1, 2), T.Z + r * Math.Sin(az));
            var C = new Vec3d(T.X + (A.X - T.X) * 0.15, T.Y + (A.Y - T.Y) * 0.85, T.Z + (A.Z - T.Z) * 0.15);
            var prev = T;
            var path = new List<Vec3d> { new(Math.Floor(lx * Ht) + 0.5, Ht + 0.5, Math.Floor(lz * Ht) + 0.5) };
            const int k = 40;
            for (int j = 1; j <= k; j++)
            {
                double t = (double)j / k, u = 1 - t;
                var q = new Vec3d(u * u * T.X + 2 * u * t * C.X + t * t * A.X, u * u * T.Y + 2 * u * t * C.Y + t * t * A.Y, u * u * T.Z + 2 * u * t * C.Z + t * t * A.Z);
                if (limbs == null) Line(prev, q, t < logShare ? Log : Branchy);
                path.Add(q);
                prev = q;
                limbPts.Add(q);
            }
            double dx = Math.Cos(az), dz = Math.Sin(az);
            for (int j = 0; j < (int)(R * 0.35); j++)
            {
                double nx = prev.X + dx, nz = prev.Z + dz;
                var q = new Vec3d(nx, Surface(Math.Sqrt((nx - T.X) * (nx - T.X) + (nz - T.Z) * (nz - T.Z))) - 2.2, nz);
                if (limbs == null) Line(prev, q, Branchy);
                path.Add(q);
                prev = q;
                limbPts.Add(q);
            }
            limbs?.Add(path, 12, 6);
        }

        // Leaves through the top of the dome, twigs back to the nearest limb, and the hanging curtains.
        int m = (int)(Math.PI * R * R * 1.2);
        var hang = new List<(Vec3d p, double f)>();
        for (int i = 0; i < m; i++)
        {
            double r = R * Math.Sqrt(rand.NextFloat()), a = U(0, GameMath.TWOPI);
            var p = new Vec3d(T.X + r * Math.Cos(a), Surface(r) - U(0, 1.6f), T.Z + r * Math.Sin(a));
            Put(p.X, p.Y, p.Z, Leaf);
            if (rand.NextFloat() < (limbs == null ? 0.25f : 0.12f)) // real twigs are in the way more than leaves
            {
                Vec3d near = null; double best = double.MaxValue;
                foreach (var q in limbPts) { double d = q.SquareDistanceTo(p); if (d < best) { best = d; near = q; } }
                if (near != null && best < 16)
                {
                    if (limbs == null) Line(near, p, Branchy);
                    else limbs.Add(new List<Vec3d> { near, p }, 4, 4);
                }
            }
            if (r > R * 0.3 && rand.NextFloat() < 0.35f) hang.Add((p, r / R));
        }
        foreach (var (p, f) in hang)
        {
            double clear = 1 + (Ht + 1) * Math.Max(0, 1 - f);
            int len = (int)((p.Y - clear) * U(0.35f, 1f));
            for (int j = 1; j <= len; j++) Put(p.X, p.Y - j, p.Z, Leaf);
        }

        // The highest leaf of each column gets the branchy "top" leaves, as the game's willow does.
        var top = new Dictionary<(int, int), int>();
        foreach (var k in v.Blocks.Keys)
            if (!top.TryGetValue((k.x, k.z), out int y) || k.y > y) top[(k.x, k.z)] = k.y;
        foreach (var ((x, z), y) in top)
            if (v.Blocks[(x, y, z)] == Leaf) v.Blocks[(x, y, z)] = Branchy;

        limbs?.PutInto(v.Blocks, Slim);
        return v.Blocks;
    }
}
