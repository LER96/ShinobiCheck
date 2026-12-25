using static Constants;

public class TaskPatrol : BehaviourNode
{
    private BaseEnemy _enemy;

    public TaskPatrol(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        GridTile target = _enemy.GetNextPatrolPoint();
        if (!target) return BehaviourState.Failure;

        if (_enemy.CharacterPosition == target.TilePositionInt)
        {
            _enemy.AdvancePatrol();
            target = _enemy.GetNextPatrolPoint();
        }

        if (_enemy.CharacterPosition == target.TilePositionInt) _enemy.FacePost();     // he guards one spot
        else _enemy.MoveTowards(target.TilePositionInt);
        return BehaviourState.Success;
    }
}
