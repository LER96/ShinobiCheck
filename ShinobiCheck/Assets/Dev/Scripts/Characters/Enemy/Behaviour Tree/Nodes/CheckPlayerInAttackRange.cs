using UnityEngine;
using static Constants;

public class CheckPlayerInAttackRange : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInAttackRange(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        Player player = _enemy.Target;
        if (!player) return BehaviourState.Failure;
        
        TileMap map = ServiceLocator.Get<IGameStateService>().TileMap;
        if(!map) return BehaviourState.Failure;

        int dist = map.GetDistance(_enemy.CharacterPosition, player.CharacterPosition);

        return dist <= _enemy.AttackRange ? BehaviourState.Success : BehaviourState.Failure;
    }
}