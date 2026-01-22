using UnityEngine;
using static EnumHandler;

public class TaskAttackPlayer : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskAttackPlayer(BaseEnemy enemy) : base()
    {
        _enemy = enemy;
    }

    public override BehaviourState Evalute()
    {
        // Execute the attack logic defined in your BaseEnemy script
        _enemy.PerformAttack();

        // In turn-based games, an attack usually ends the turn
        _state = BehaviourState.Success;
        return _state;
    }
}
