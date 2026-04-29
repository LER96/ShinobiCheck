using UnityEngine;
using static EnumHandler;

public class CheckPlayerInAttackRange : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInAttackRange(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        Player player = _enemy.Target;
        if (!player) return BehaviourState.Failure;

        int dist = Mathf.Abs(_enemy.CharacterPosition.x - player.CharacterPosition.x)
                   + Mathf.Abs(_enemy.CharacterPosition.y - player.CharacterPosition.y);

        return dist <= _enemy.AttackRange ? BehaviourState.Success : BehaviourState.Failure;
    }
}