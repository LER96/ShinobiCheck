using System.Collections.Generic;

public interface ILevelService
{
    LevelSO CurrentLevel { get; }
    IReadOnlyList<BaseEnemy> SpawnedEnemies { get; }
    Player SpawnedPlayer { get; }

    void LoadLevel(LevelSO level);
    void UnloadLevel();
}
