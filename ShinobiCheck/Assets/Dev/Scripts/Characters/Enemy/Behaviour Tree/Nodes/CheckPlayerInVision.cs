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

        Vector3 toPlayer = player.transform.position - _enemy.transform.position;
        float distance = toPlayer.magnitude;

        if (distance > _enemy.VisionRange) return BehaviourState.Failure;

        float angleToPlayer = Vector2.Angle(_enemy.FacingDirection, new Vector2(toPlayer.x,toPlayer.z));

        if (angleToPlayer <= _enemy.ViewAngle / 2f)
        {
            if (HasLineOfSight(_enemy.Eyes.position, player.Center.position, player.gameObject))
            {
                parent.SetData("targetPos", player.CharacterPosition);
                return BehaviourState.Success;
            }
        }
        parent.ClearData("targetPos");
        return BehaviourState.Failure;
    }

    private bool HasLineOfSight(Vector3 start, Vector3 end, GameObject targetPlayer)
    {
        Vector3 direction = (end - start);
        float dist = direction.magnitude;

        if (Physics.Raycast(start, direction.normalized, out RaycastHit hit, _enemy.VisionRange))
         {

            if (hit.collider.gameObject == targetPlayer)
            {
                return true;
            }
        }

        // If it hit a wall, or nothing at all
        return false;
    }
    private bool HasLineOfSight(Vector3 start, Vector3 end)
    {
        Vector3 dirrection= (end- start).normalized;

        if(Physics.Raycast(start,dirrection, _enemy.VisionRange))
        {
            return true;
        }
        return false;
    }
}
