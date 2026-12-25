using UnityEngine;
using System.Collections.Generic;

public interface ICombatService
{
    bool InCombat { get; }
    List<BaseEnemy> CombatEnemies { get; }

    /// <summary>The enemy the player's next attack will hit.</summary>
    BaseEnemy Target { get; }

    /// <summary>Pick who the next attack hits and turn the camera to him. Only on the player's turn.</summary>
    void AimAt(BaseEnemy enemy);

    void StartCombat(Character initiator, Character target);
    void JoinCombat(BaseEnemy enemy);
    void EndCombat();

    /// <summary>The next enemy on his way to this fight, and in how many rounds he gets there. Null when nobody is.</summary>
    (BaseEnemy enemy, int rounds)? NextArrival();

    // Player turn actions
    void ExecutePlayerCombatAction(SkillNodeSO skill, BaseEnemy targetEnemy);
    void ExecutePlayerPass();
    void ExecutePlayerDodge();
    void ExecutePlayerRun();
    void ExecutePlayerSmokeBomb();
    void ExecutePlayerDeflect(bool success);
    float EscapeChance(bool withSmoke);

    // Enemy turn
    void BlockAttack();
}
