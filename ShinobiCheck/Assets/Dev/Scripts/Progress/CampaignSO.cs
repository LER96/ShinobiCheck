using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The world map and the skill tree: the brothers, the regions in the order they open, and the
/// branches of skills. Which levels are open follows from which ones are finished.
/// </summary>
[CreateAssetMenu(fileName = "Campaign", menuName = "ScriptableObject/Level/Campaign")]
public class CampaignSO : ScriptableObject
{
    [Serializable]
    public class Region
    {
        public string title;
        [Tooltip("Who has to fall to open the next region, e.g. 'the Bishop'.")]
        public string ruler;
        [Tooltip("Painted behind the region on the map.")]
        public Sprite picture;
        [Tooltip("The chess piece that rules it.")]
        public Sprite emblem;
        [Tooltip("Open together with the region, in any order.")]
        public List<LevelSO> levels = new();
        [Tooltip("The first opens when every level is finished, and each one after it when the last has fallen.")]
        public List<LevelSO> bosses = new();
    }

    [Serializable]
    public class SkillBranch
    {
        public string title;
        [Tooltip("From the top down. A line joins each skill to its parent.")]
        public List<SkillNodeSO> skills = new();
    }

    [Tooltip("Hikaru, then Kage.")]
    public List<PlayerSO> brothers = new();
    public List<Region> regions = new();
    public List<SkillBranch> branches = new();

    /// <param name="isDone">Whether a level is finished.</param>
    public bool IsOpen(Region region, Func<LevelSO, bool> isDone)
    {
        int index = regions.IndexOf(region);
        return index == 0 || regions[index - 1].bosses.All(isDone);
    }

    public bool IsOpen(LevelSO level, Func<LevelSO, bool> isDone)
    {
        foreach (Region region in regions)
        {
            if (region.levels.Contains(level)) return IsOpen(region, isDone);
            int boss = region.bosses.IndexOf(level);
            if (boss >= 0) return IsOpen(region, isDone) && region.levels.All(isDone) && region.bosses.Take(boss).All(isDone);
        }
        return false;
    }
}
