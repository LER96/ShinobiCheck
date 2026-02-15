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
        object data = GetData("targetPos");
        if (data == null) return BehaviourState.Failure;

        Vector2Int lastKnown = (Vector2Int)data;

        if (_enemy.CharacterPosition == lastKnown)
        {
            ClearData("targetPos");
            return BehaviourState.Failure;
        }

        _enemy.MoveTowards(lastKnown);
        return BehaviourState.Success;
    }
}
