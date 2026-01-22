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

        // Check if we have arrived at the waypoint
        if (_enemy.CharacterPosition == targetTile.TilePositionInt)
        {
            _enemy.AdvancePatrol(); // Switch to next waypoint
            targetTile = _enemy.GetNextPatrolPoint();
        }

        // Move one step toward the waypoint
        _enemy.MoveTowards(targetTile.TilePositionInt);

        _state = BehaviourState.Success;
        return _state;
    }
}
