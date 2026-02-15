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
        object target = GetData("targetPos");
        if (target == null) return BehaviourState.Failure;

        Player player = PlayerManager.Instance.PlayerCharacter;
        if (player == null) return BehaviourState.Failure;

        Vector2Int data= (Vector2Int) target;
        if(data==null) return BehaviourState.Failure;

        if(data!= player.CharacterPosition) return BehaviourState.Failure;

        int dist = Mathf.Abs(_enemy.CharacterPosition.x - data.x) +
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
