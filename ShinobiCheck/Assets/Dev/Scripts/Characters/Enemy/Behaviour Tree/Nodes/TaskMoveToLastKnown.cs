using static Constants;

public class TaskMoveToLastKnown : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskMoveToLastKnown(BaseEnemy enemy) : base() => _enemy = enemy;

    // Failure when he is there or can't get closer, which falls through to searching.
    public override BehaviourState Evalute()
        => !_enemy.IsSearching && _enemy.MoveTowards(_enemy.LastKnownPlayerPos) ? BehaviourState.Success : BehaviourState.Failure;
}
