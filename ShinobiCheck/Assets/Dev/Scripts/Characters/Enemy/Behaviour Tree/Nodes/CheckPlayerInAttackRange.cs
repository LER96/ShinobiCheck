using static Constants;

public class CheckPlayerInAttackRange : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInAttackRange(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute() => _enemy.FindTarget() ? BehaviourState.Success : BehaviourState.Failure;
}
