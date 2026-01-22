using UnityEngine;
using static EnumHandler;

public class TaskMoveToTarget : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskMoveToTarget(BaseEnemy enemy) : base()
    {
        _enemy = enemy;
    }

    public override BehaviourState Evalute()
    {
        // Retrieve the position saved by the Vision node
        object data = GetData("targetPos");

        if (data == null) return BehaviourState.Failure;

        Vector2Int targetPos = (Vector2Int)data;

        // Tell enemy to move one step toward the player
        _enemy.MoveTowards(targetPos);

        _state = BehaviourState.Success;
        return _state;
    }
}
