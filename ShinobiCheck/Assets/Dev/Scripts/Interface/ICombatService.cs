using UnityEngine;
using System.Collections.Generic;

public interface ICombatService
{
    bool InCombat { get; }
    List<BaseEnemy> CombatEnemies { get; }
    void StartCombat(Character initiator, Character target);
    void JoinCombat(BaseEnemy enemy);
    void EndCombat();

    // Player turn actions
    void ExecutePlayerCombatAction(SkillNodeSO skill, BaseEnemy targetEnemy);
    void ExecutePlayerDodge();
    void ExecutePlayerDeflectStance();
    void ExecutePlayerRun();
    void ExecutePlayerSmokeBomb();
}
