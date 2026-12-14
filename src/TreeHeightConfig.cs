using System.Collections.Generic;

namespace RealisticTreeHeights;

/// <summary>
/// Stored as ModConfig/realistictreeheights.json. Delete the file to get fresh defaults.
/// </summary>
public class TreeHeightConfig
{
    /// <summary>Turn the whole mod off without uninstalling it.</summary>
    public bool Enabled = true;

    /// <summary>Applied on top of every factor. 1.0 = real height, 0.5 = half of real height.</summary>
    public float GlobalMultiplier = 1.0f;

    /// <summary>Height factor for tree generators with no entry in Generators (trees added by other mods).</summary>
    public float UnknownGeneratorFactor = 2.5f;

    /// <summary>
    /// Unknown generators with a sizeMultiplier below this are treated as shrubs and left alone.
    /// Set to 0 to scale every unknown generator.
    /// </summary>
    public float UnknownMinSizeMultiplier = 0.5f;

    /// <summary>
    /// If another mod already changed a vanilla tree's sizeMultiplier or trunk widthloss,
    /// adjust the factor so the result still lands near real height instead of stacking.
    /// </summary>
    public bool CompensateForOtherTreeMods = true;

    /// <summary>Write one line per scaled generator to server-main.log.</summary>
    public bool LogChanges = true;

    /// <summary>
    /// Height factor per generator, relative to vanilla. Key is the generator code, such as
    /// "game:englishoak" or "somemod:mytree"; a key without a domain means "game:".
    /// 1.0 leaves a tree unchanged, 2.0 doubles its height. A vanilla generator missing here
    /// falls back to the built-in default.
    /// </summary>
    public Dictionary<string, float> Generators = new(Defaults.Factors);
}
