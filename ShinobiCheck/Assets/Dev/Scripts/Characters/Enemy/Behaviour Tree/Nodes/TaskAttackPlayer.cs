using static Constants;

public class TaskAttackPlayer : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskAttackPlayer(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        _enemy.PerformAttack();
        return BehaviourState.Success;
    }
}