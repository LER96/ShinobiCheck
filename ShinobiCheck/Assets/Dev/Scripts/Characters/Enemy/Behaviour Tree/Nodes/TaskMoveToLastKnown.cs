using UnityEngine;
using static EnumHandler;

public class TaskMoveToLastKnown : BehaviourNode
{
    private BaseEnemy _enemy;
    public TaskMoveToLastKnown(BaseEnemy enemy) => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        object data = parent.GetData("targetPos");
        if (data == null) return BehaviourState.Failure;

        Vector2Int lastKnown = (Vector2Int)data;

        if (_enemy.CharacterPosition == lastKnown)
        {
            parent.ClearData("targetPos");
            return BehaviourState.Failure;
        }

        _enemy.MoveTowards(lastKnown);
        return BehaviourState.Success;
    }
}