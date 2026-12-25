using static Constants;

/// <summary>He is where he last saw something: look around until his meter runs out.</summary>
public class TaskSearch : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskSearch(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        _enemy.Search();
        return BehaviourState.Success;
    }
}
