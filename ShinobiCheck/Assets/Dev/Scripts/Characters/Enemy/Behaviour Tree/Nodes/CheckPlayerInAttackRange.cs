using UnityEngine;
using static EnumHandler;
public class CheckPlayerInAttackRange : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInAttackRange(BaseEnemy enemy) : base()
    {
        _enemy = enemy;
    }

    public override BehaviourState Evalute()
    {
        Player player = PlayerManager.Instance.PlayerCharacter;
        if (player == null) return BehaviourState.Failure;

        // Manhattan distance (Grid steps)
        int dist = Mathf.Abs(_enemy.CharacterPosition.x - player.CharacterPosition.x) +
                   Mathf.Abs(_enemy.CharacterPosition.y - player.CharacterPosition.y);

        if (dist <= _enemy.AttackRange)
        {
            _state = BehaviourState.Success;
            return _state;
        }

        _state = BehaviourState.Failure;
        return _state;
    }
}
