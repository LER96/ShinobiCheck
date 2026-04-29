using static EnumHandler;

public class TaskMoveToTarget : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskMoveToTarget(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        if (_enemy.CharacterPosition == _enemy.TargetPosition)
            return BehaviourState.Failure;

        _enemy.MoveTowards(_enemy.TargetPosition);
        return BehaviourState.Success;
    }
}