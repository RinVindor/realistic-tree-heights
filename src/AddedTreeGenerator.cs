using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace RealisticTreeHeights;

/// <summary>The shape of a species the mod adds: its numbers, and which generator grows it.</summary>
public abstract class TreeForm
{
    /// <summary>Height in blocks of a tree of size 1.</summary>
    public float TypicalHeight;

    /// <param name="source">The game's generator that lends its blocks and forest floor.</param>
    /// <returns>Null if the source can't be read.</returns>
    public abstract AddedTreeGenerator Create(ITreeGenerator source, TreeGenConfig cfg, float heightScale, float crownScale = 1f);

    protected static bool CanUse(ITreeGenerator source, TreeGenConfig cfg) =>
        source is TreeGen && cfg?.treeBlocks != null && cfg.treeBlocks.logBlockId > 0 && cfg.treeBlocks.leavesBlockId > 0;
}

/// <summary>Base for the generators of the species the mod adds (<see cref="NewTrees"/>), which borrow a game tree's blocks.</summary>
public abstract class AddedTreeGenerator : OwnTreeGenerator
{
    /// <summary>The game's generator the blocks and the forest floor come from.</summary>
    internal ITreeGenerator Source { get; }

    protected AddedTreeGenerator(ITreeGenerator source, TreeGenConfig cfg, float heightScale, float crownScale)
        // Same blocks and forest floor as the source, but the size is used as it is.
        : base(new TreeGenConfig { sizeMultiplier = 1f, treeBlocks = cfg.treeBlocks, Treetype = cfg.Treetype }, ForestFloorOf(source), heightScale, crownScale,
            cfg.treeBlocks.logBlockId, cfg.treeBlocks.leavesBlockId,
            cfg.treeBlocks.leavesBranchyBlockId > 0 ? cfg.treeBlocks.leavesBranchyBlockId : cfg.treeBlocks.leavesBlockId)
    {
        Source = source;
    }
}
