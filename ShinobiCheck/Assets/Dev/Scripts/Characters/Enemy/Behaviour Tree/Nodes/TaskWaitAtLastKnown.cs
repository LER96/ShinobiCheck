using UnityEngine;
using static EnumHandler;

public class TaskWaitAtLastKnown : BehaviourNode
{
    private BaseEnemy _enemy;
    private float _waitDuration;
    private float _waitStartTime = -1f;

    public TaskWaitAtLastKnown(BaseEnemy enemy, float waitDuration = 3f) : base()
    {
        _enemy = enemy;
        _waitDuration = waitDuration;
    }

    public override BehaviourState Evalute()
    {
        if (_waitStartTime < 0f)
            _waitStartTime = Time.time;

        if (Time.time - _waitStartTime >= _waitDuration)
        {
            _waitStartTime = -1f;
            _enemy.BT.SetState(EnemyState.Patrol);
            return BehaviourState.Success;
        }

        return BehaviourState.Running;
    }
}