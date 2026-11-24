using UnityEngine;

[System.Serializable]
public class DungeonData
{
    #region Location Data
    public int GetSeed() => $"{DungeonSeed}_{RunTier}_{Biome}_{Coordinate.x}_{Coordinate.y}".GetHashCode();
    public int DungeonSeed;
    public int RunTier;
    public DungeonManager.BiomeEnum Biome;
    public Vector2Int Coordinate;
    #endregion

    #region Upgrade Data
    public int UpgradeCount;
    #endregion

    #region Modifier Data
    public int EliteTier;
    public int BossTier;
    public int FinalBossTier;
    #endregion

    #region Info
    public int RunLoop => (Coordinate.y - 1) / DungeonManager.I.GetLoopRoomCount();
    public bool IsElite => EliteTier > 0;
    public bool IsBoss => BossTier > 0;
    public bool IsFinalBoss => FinalBossTier > 0;
    #endregion

    #region Init
    public DungeonData(int seed = 0, int runTier = 1)
    {
        this.DungeonSeed = seed;
        this.RunTier = runTier;
        this.UpgradeCount = 1;
    }

    public DungeonData Clone()
    {
        var clone = new DungeonData();
        clone.DungeonSeed = this.DungeonSeed;
        clone.Coordinate = this.Coordinate;
        clone.RunTier = this.RunTier;
        clone.Biome = this.Biome;
        clone.UpgradeCount = this.UpgradeCount;
        clone.EliteTier = this.EliteTier;
        clone.BossTier = this.BossTier;
        clone.FinalBossTier = this.FinalBossTier;
        return clone;
    }
    #endregion
}
