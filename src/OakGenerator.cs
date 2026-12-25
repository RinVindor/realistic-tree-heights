using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>
/// Grows an English oak (Quercus robur) in the real species' form, in place of the game's englishoak
/// generator. The game's TreeGen grows a tall trunk with short, straight side branches, so a scaled-up
/// oak is a narrow column; a real open-grown oak has a short trunk that splits low into a few heavy,
/// twisting limbs under a broad, lumpy crown about as wide as the tree is tall. This one builds:
/// - a short, slightly bent trunk (18-26% of the height), 2x2 from 20 m, with a flared foot from 28 m;
/// - 3 to 5 main limbs from the top of the trunk, rising at 30-60 degrees and wandering as they go, each
///   forking into 2 or 3 smaller limbs, plus a leader into the top of the crown;
/// - 1 or 2 low limbs off the trunk itself that reach out almost level, the oak's typical heavy low limb;
/// - the crown: clumps of leaves at the limb tips and over the top and sides of a broad, flattened dome,
///   each joined to the nearest limb by a twig of branchy leaves. The underside stays open, so the limbs
///   show from below.
/// Sizes follow the game's size roll: the typical oak is about 23 m tall with a crown about as wide.
/// Blocks come from the oak's own treegen file: logs, leaves and branchy leaves.
///
/// With slim branches (config SlimBranches) the same oak grows as one in a forest does: the trunk keeps its full width
/// for 65% of the height, the main limbs leave it one above the other, and every limb and twig is a chain of
/// <see cref="BlockTreeBranch"/>s that thins out from 12/16 of a block to 4/16 (<see cref="SlimLimbs"/>).
/// </summary>
public class OakGenerator : OwnTreeGenerator
{
    /// <summary>Height in blocks of a tree at the median worldgen size.</summary>
    public const float TypicalHeight = 24f;
    /// <summary>Median of size x sizeMultiplier for englishoak in worldgen.</summary>
    private static readonly float TypicalSize = Defaults.TypicalSizes["game:englishoak"] * Defaults.Vanilla["game:englishoak"].SizeMultiplier;

    /// <summary>Null if the game's oak can't be read (another mod's generator, or a renamed field).</summary>
    public static OakGenerator TryCreate(ITreeGenerator original, TreeGenConfig cfg, float heightScale, float crownScale = 1f, int[] branchIds = null)
    {
        if (original is not TreeGen || cfg?.treeBlocks == null) return null;
        var b = cfg.treeBlocks;
        int branchy = b.leavesBranchyBlockId > 0 ? b.leavesBranchyBlockId : b.leavesBlockId;
        if (b.logBlockId <= 0 || b.leavesBlockId <= 0) return null;
        return new OakGenerator(cfg, ForestFloorOf(original), heightScale, crownScale, b.logBlockId, b.leavesBlockId, branchy) { branchIds = branchIds };
    }

    public OakGenerator(TreeGenConfig config, ForestFloorSystem forestFloor, float heightScale, float crownScale, int logId, int leavesId, int branchyId)
        : base(config, forestFloor, heightScale, crownScale, logId, leavesId, branchyId) { }

    internal override Dictionary<(int x, int y, int z), int> Shape(float size, IRandom rand)
    {
        float U(float a, float b) => a + (b - a) * rand.NextFloat();
        Vec3d Jitter(double s) => new Vec3d(U(-1, 1) * s, U(-1, 1) * s, U(-1, 1) * s);
        var v = new Voxels();

        float H = GameMath.Clamp(TypicalHeight * size / TypicalSize * heightScale, 6f, 36f);
        int Hb = Math.Max(2, (int)Math.Round(H * U(0.18f, 0.26f)));
        float R = Math.Max(2.5f, H * U(0.33f, 0.42f) * crownScale);
        bool wide = H >= 20;

        bool slim = branchIds != null;
        var limbs = slim ? new SlimLimbs(GameMath.Clamp(H / 20f, 0.5f, 1f)) : null;
        // With slim branches the trunk goes on into the crown, and stands straighter so its 2x2 seldom steps sideways.
        int Ht = slim ? Math.Max(Hb + 2, (int)Math.Round(H * 0.65f)) : Hb;
        float straight = slim ? 0.45f : 1f, middle = slim ? 0.5f : 0f;

        // Trunk: a slight lean and a gentle bend.
        float lx = U(-0.08f, 0.08f), lz = U(-0.08f, 0.08f), bend = U(0, GameMath.TWOPI);
        var trunk = new List<Vec3d>();
        for (int y = 0; y <= Ht; y++)
        {
            double w = 0.4 * straight * Math.Sin(y * 0.5 + bend);
            double x = middle + lx * straight * y + w * 0.6, z = middle + lz * straight * y + w * 0.8;
            if (slim) { x = Math.Floor(x); z = Math.Floor(z); } // so limbs start inside the trunk's own blocks
            v.Put(x, y, z, Log);
            if (wide && (y < Ht || slim)) { v.Put(x + 1, y, z, Log); v.Put(x, y, z + 1, Log); v.Put(x + 1, y, z + 1, Log); }
            trunk.Add(new Vec3d(x + (wide ? 1 : 0.5), y + 0.5, z + (wide ? 1 : 0.5)));
        }
        if (slim) limbs.AddTrunk(v.Blocks.Keys);
        if (H >= 28)
        {
            // Root flare: a few logs at the foot, around the 2x2.
            foreach (var (fx, fz) in new[] { (-1, 0), (2, 0), (0, -1), (0, 2), (-1, 1), (2, 1), (1, -1), (1, 2) })
                if (rand.NextFloat() < 0.6f) v.Put(trunk[0].X - 1 + fx + 0.5, 0, trunk[0].Z - 1 + fz + 0.5, Log);
        }
        var T = trunk[Hb];

        // The crown's outline: a broad dome, flatter below. top(r) and bottom(r) at distance r from the axis.
        double cy = Hb + (H - Hb) * 0.4, up = H - cy, down = Math.Max(1, cy - Hb);
        // Real oaks are rarely round: the crown reaches further on some sides than others.
        float p1 = U(0, GameMath.TWOPI), p2 = U(0, GameMath.TWOPI);
        double Reach(double az) => R * (1 + 0.14 * Math.Sin(2 * az + p1) + 0.09 * Math.Sin(3 * az + p2));
        double Ell(double r) => Math.Sqrt(Math.Max(0, 1 - (r / R) * (r / R)));
        double Top(double r) => cy + up * Ell(r);
        double Bottom(double r) => cy - down * Ell(r);

        var limbPts = new List<Vec3d>();
        var tips = new List<Vec3d>();

        // A limb wanders from its start towards a target, turning a little at each step; the first part
        // (logShare of its length) is logs, the rest branchy leaves.
        // thick and thin: a slim branch's size in sixteenths of a block, at its start and its tip.
        List<Vec3d> Limb(Vec3d from, Vec3d dir, Vec3d target, double logShare, double wander, int thick, int thin)
        {
            var path = new List<Vec3d> { from };
            var p = from.Clone();
            var d = dir.Clone().Normalize();
            double dist0 = from.DistanceTo(target);
            int max = (int)(dist0 * 1.6) + 2;
            for (int s = 0; s < max; s++)
            {
                var to = new Vec3d(target.X - p.X, target.Y - p.Y, target.Z - p.Z);
                double left = to.Length();
                if (left < 1) break;
                to.Mul(1 / left);
                double pull = 0.12 + 0.5 * (1 - Math.Min(1, left / dist0)); // steer harder near the end
                d = new Vec3d(d.X * (1 - pull) + to.X * pull, d.Y * (1 - pull) + to.Y * pull, d.Z * (1 - pull) + to.Z * pull).Add(Jitter(wander)).Normalize();
                var q = p.AddCopy(d.X, d.Y, d.Z);
                // The axe only follows a tree outwards twice as far as it is above the cut, so limbs stay above that line.
                double reach = Math.Sqrt((q.X - T.X) * (q.X - T.X) + (q.Z - T.Z) * (q.Z - T.Z));
                q.Y = Math.Max(q.Y, Math.Min(reach / 2 + 2.5, p.Y + 1));
                double done = 1 - Math.Min(1, left / dist0);
                if (!slim) v.Line(p, q, done < logShare ? Log : Branchy);
                p = q;
                path.Add(q);
                if (done > 0.3) limbPts.Add(q);
            }
            tips.Add(p);
            limbs?.Add(path, thick, thin);
            return path;
        }

        // r is given for an even crown and stretched to the crown's reach on that side.
        Vec3d Target(double az, double r, double f) { double k = Reach(az) / R; return new Vec3d(T.X + r * k * Math.Cos(az), Bottom(r) + (Top(r) - Bottom(r)) * f, T.Z + r * k * Math.Sin(az)); }
        Vec3d Dir(double az, double elev) => new Vec3d(Math.Cos(az) * Math.Cos(elev), Math.Sin(elev), Math.Sin(az) * Math.Cos(elev));

        float logShare = 0.45f + 0.2f * GameMath.Clamp((H - 10) / 20f, 0, 1);
        int n = 3 + rand.NextInt(3);
        float az0 = U(0, GameMath.TWOPI);
        var limbAz = new List<double>();
        // On a tall trunk the limbs start one above the other, and neighbours are never next in height.
        int[] order = n == 3 ? new[] { 0, 2, 1 } : n == 4 ? new[] { 0, 2, 1, 3 } : new[] { 0, 3, 1, 4, 2 };
        for (int i = 0; i < n; i++)
        {
            double az = az0 + i * GameMath.TWOPI / n + U(-0.4f, 0.4f);
            limbAz.Add(az);
            double r = R * U(0.45f, 0.7f);
            float elev = U(0.5f, 1.05f);
            var to = Target(az, r, U(0.45f, 0.75f));
            var start = T;
            if (slim)
            {
                start = trunk[(int)Math.Round(Hb + (Ht - 2 - Hb) * order[i] / (n - 1.0))];
                to.Y = Math.Min(H - 2, Math.Max(to.Y, start.Y + 2.5));
                elev *= 0.7f;
            }
            var path = Limb(start, Dir(az, elev), to, logShare, 0.3, 12, 6);
            // Forks: smaller limbs off the main limb, spreading to the sides and outwards.
            int forks = 2 + rand.NextInt(2);
            for (int f = 0; f < forks && path.Count > 4; f++)
            {
                var from = path[(int)(path.Count * U(0.3f, 0.7f))];
                double faz = az + (f % 2 == 0 ? 1 : -1) * U(0.35f, 0.9f);
                double fr = R * U(0.6f, 0.95f);
                Limb(from, Dir(faz, U(0.2f, 0.7f)), Target(faz, fr, U(0.3f, 0.7f)), logShare * 0.5, 0.35, 8, 4);
            }
        }
        Limb(trunk[Ht], Dir(U(0, GameMath.TWOPI), 1.4), new Vec3d(T.X + U(-1, 1) * R * 0.15, H - U(1.5f, 3f), T.Z + U(-1, 1) * R * 0.15), logShare, 0.25, 12, 4);

        // Low limbs off the trunk, reaching out almost level between the main limbs.
        int low = H >= 12 ? 1 + rand.NextInt(2) : 0;
        for (int i = 0; i < low; i++)
        {
            int y = Math.Max(2, (int)(Hb * U(0.6f, 0.9f)));
            double az = limbAz[rand.NextInt(limbAz.Count)] + GameMath.PI / n;
            double r = R * U(0.75f, 0.95f);
            double k = Reach(az) / R;
            var tgt = new Vec3d(T.X + r * k * Math.Cos(az), Math.Max(y + 1, Bottom(r) + 1.5), T.Z + r * k * Math.Sin(az));
            var path = Limb(trunk[Math.Min(y, Hb)], Dir(az, U(0.15f, 0.35f)), tgt, logShare * 0.8, 0.3, 10, 6);
            if (path.Count > 4)
            {
                var from = path[path.Count / 2];
                double faz = az + (rand.NextFloat() < 0.5f ? 1 : -1) * U(0.4f, 0.8f);
                Limb(from, Dir(faz, 0.4), Target(faz, R * U(0.6f, 0.85f), U(0.2f, 0.5f)), 0.2, 0.35, 8, 4);
            }
        }

        // Clumps of leaves: at each tip, and over the top and sides of the dome.
        float clumpScale = GameMath.Clamp(R / 10f, 0.6f, 1.25f);
        void Clump(Vec3d c, double rc)
        {
            double ry = rc * 0.7;
            int ri = (int)Math.Ceiling(rc);
            for (int dx = -ri; dx <= ri; dx++)
                for (int dy = -ri; dy <= ri; dy++)
                    for (int dz = -ri; dz <= ri; dz++)
                    {
                        double q = (dx * dx + dz * dz) / (rc * rc) + dy * dy / (ry * ry);
                        if (q > 1 || rand.NextFloat() < q * 0.45) continue;
                        v.Put(c.X + dx, c.Y + dy, c.Z + dz, Leaf);
                    }
        }
        Vec3d Nearest(Vec3d p)
        {
            Vec3d near = null; double best = double.MaxValue;
            foreach (var q in limbPts) { double d = q.SquareDistanceTo(p); if (d < best) { best = d; near = q; } }
            return near;
        }

        foreach (var t in tips) Clump(t, U(1.8f, 2.8f) * clumpScale);
        int m = (int)(R * R * 0.8);
        for (int i = 0; i < m; i++)
        {
            double r = R * Math.Sqrt(U(0.05f, 1f)), a = U(0, GameMath.TWOPI);
            double top = Top(r), bottom = Bottom(r), k = Reach(a) / R;
            var c = new Vec3d(T.X + r * k * Math.Cos(a), top - (top - bottom) * U(0.05f, 0.55f), T.Z + r * k * Math.Sin(a));
            var near = Nearest(c);
            if (near == null || near.DistanceTo(c) > R * 0.6) continue;
            if (slim) limbs.Add(new List<Vec3d> { near, c }, 4, 4);
            else v.Line(near, c, Branchy);
            Clump(c, U(1.2f, 2.8f) * clumpScale);
        }

        limbs?.PutInto(v.Blocks, Slim);
        return v.Blocks;
    }
}
