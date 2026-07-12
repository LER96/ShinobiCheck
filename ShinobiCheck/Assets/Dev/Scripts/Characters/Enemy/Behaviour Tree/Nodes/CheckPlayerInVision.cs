using UnityEngine;
using static Constants;

public class CheckPlayerInVision : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInVision(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        Player player = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        if (!player) return BehaviourState.Failure;

        Vector3 toPlayer = player.transform.position - _enemy.transform.position;
        float distance = toPlayer.magnitude;

        if (distance > _enemy.VisionRange) return BehaviourState.Failure;

        float angleToPlayer = Vector2.Angle(_enemy.FacingDirection, new Vector2(toPlayer.x, toPlayer.z));

        if (angleToPlayer <= _enemy.ViewAngle / 2f)
        {
            if (HasLineOfSight(_enemy.Eyes.position, player.Center.position, player.gameObject))
            {
                SetData("targetPos", player.CharacterPosition);
                return BehaviourState.Success;
            }
        }

        object target = GetData("targetPos");
        if (target == null)
            return BehaviourState.Failure;
        else
            return BehaviourState.Success;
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
        return false;
        
        return false;
    }

}
