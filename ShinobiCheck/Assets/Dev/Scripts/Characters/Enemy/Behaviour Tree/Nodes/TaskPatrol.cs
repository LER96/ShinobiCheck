using UnityEngine;
using static EnumHandler;

public class TaskPatrol : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskPatrol(BaseEnemy enemy) : base()
    {
        _enemy = enemy;
    }

    public override BehaviourState Evalute()
    {
        GridTile targetTile = _enemy.GetNextPatrolPoint();

        if (targetTile == null) return BehaviourState.Failure;

        if (_enemy.CharacterPosition == targetTile.TilePositionInt)
        {
            _enemy.AdvancePatrol();
            targetTile = _enemy.GetNextPatrolPoint();
        }

        
        _enemy.MoveTowards(targetTile.TilePositionInt);

        _state = BehaviourState.Success;
        return _state;
    }
}
