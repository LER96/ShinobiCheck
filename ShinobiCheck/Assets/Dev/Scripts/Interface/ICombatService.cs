using UnityEngine;
using System.Collections.Generic;

public interface ICombatService
{
    bool InCombat { get; }
    List<BaseEnemy> CombatEnemies { get; }

    /// <summary>The enemy the player's next attack will hit.</summary>
    BaseEnemy Target { get; }

    /// <summary>Aim at the next (+1) or previous (-1) enemy. Only on the player's turn.</summary>
    void CycleTarget(int step);

    void StartCombat(Character initiator, Character target);
    void JoinCombat(BaseEnemy enemy);
    void EndCombat();

    // Player turn actions
    void ExecutePlayerCombatAction(SkillNodeSO skill, BaseEnemy targetEnemy);
    void ExecutePlayerPass();
    void ExecutePlayerDodge();
    void ExecutePlayerRun();
    void ExecutePlayerSmokeBomb();
}
