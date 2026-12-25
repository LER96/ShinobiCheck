using static Constants;

public class TaskMoveToTarget : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskMoveToTarget(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
        => _enemy.MoveTowards(_enemy.LastKnownPlayerPos) ? BehaviourState.Success : BehaviourState.Failure;
}
