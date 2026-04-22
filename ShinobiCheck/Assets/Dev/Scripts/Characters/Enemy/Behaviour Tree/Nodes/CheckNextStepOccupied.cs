using UnityEngine;
using static EnumHandler;

public class CheckNextStepOccupied : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckNextStepOccupied(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {

        GridTile nextTile = _enemy.NextTile;

        if (nextTile == null) return BehaviourState.Failure;
        if (nextTile.CharacterTile is Player)
        {
            return BehaviourState.Success;
        }

        return BehaviourState.Failure;
    }
}
