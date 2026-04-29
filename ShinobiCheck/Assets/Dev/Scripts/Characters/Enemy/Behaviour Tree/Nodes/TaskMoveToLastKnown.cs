using UnityEngine;
using static EnumHandler;

public class TaskMoveToLastKnown : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskMoveToLastKnown(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        Vector2Int lastKnown = _enemy.LastKnownPlayerPos;

        if (_enemy.CharacterPosition == lastKnown)
            return BehaviourState.Failure; // reached it — fall through to wait

        _enemy.MoveTowards(lastKnown);
        return BehaviourState.Success;
    }
}