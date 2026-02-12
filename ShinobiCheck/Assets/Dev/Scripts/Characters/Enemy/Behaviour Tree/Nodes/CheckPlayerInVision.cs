using UnityEngine;
using static EnumHandler;

public class CheckPlayerInVision : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInVision(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        Player player = PlayerManager.Instance.PlayerCharacter;
        if (player == null) return BehaviourState.Failure;

        Vector2Int toPlayer = player.CharacterPosition - _enemy.CharacterPosition;
        float distance = toPlayer.magnitude;

        // 1. Check Distance
        if (distance > _enemy.VisionRange) return BehaviourState.Failure;

        float angleToPlayer = Vector2.Angle(_enemy.FacingDirection, (Vector2)toPlayer);

        if (angleToPlayer <= _enemy.ViewAngle / 2f)
        {
            // 3. Optional: Line of Sight Check (Raycast for walls)
            if (HasLineOfSight(_enemy.transform.position, player.transform.position))
            {
                SetData("targetPos", player.CharacterPosition);
                return BehaviourState.Success;
            }
        }

        return BehaviourState.Failure;
    }

    private bool HasLineOfSight(Vector3 start, Vector3 end)
    {
        Vector3 dirrection= (end- start).normalized;

        if(Physics.Raycast(start,dirrection, _enemy.VisionRange))
        {
            return true;
        }
        return false;
        // Simple grid raycast or check if any 'Block' tiles exist between start and end
        // For now, return true if you don't have walls blocking vision
    }
}
