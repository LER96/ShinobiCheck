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
        _enemy.PerformAttack();

        _state = BehaviourState.Success;
        return _state;
    }
}
