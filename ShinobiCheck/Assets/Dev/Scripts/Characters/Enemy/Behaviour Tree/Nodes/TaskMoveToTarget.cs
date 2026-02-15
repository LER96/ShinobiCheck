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
        object data = parent.GetData("targetPos");

        if (data == null) return BehaviourState.Failure;

        Vector2Int targetPos = (Vector2Int)data;
        _enemy.MoveTowards(targetPos);

        _state = BehaviourState.Success;
        return _state;
    }
}
