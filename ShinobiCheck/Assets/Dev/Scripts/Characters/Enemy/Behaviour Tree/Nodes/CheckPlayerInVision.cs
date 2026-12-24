using UnityEngine;
using static Constants;

public class CheckPlayerInVision : BehaviourNode
{
    private BaseEnemy _enemy;

    public CheckPlayerInVision(BaseEnemy enemy) : base() => _enemy = enemy;

    public override BehaviourState Evalute()
    {
        if (!ServiceLocator.TryGet<IPartyService>(out var party)) return BehaviourState.Failure;

        // Either brother can be spotted, so test them all before giving up.
        foreach (Player brother in party.Brothers)
        {
            if (!brother || !brother.gameObject.activeInHierarchy) continue;

            Vector3 toPlayer = brother.transform.position - _enemy.transform.position;
            if (toPlayer.magnitude > _enemy.VisionRange) continue;

            float angleToPlayer = Vector2.Angle(_enemy.FacingDirection, new Vector2(toPlayer.x, toPlayer.z));
            if (angleToPlayer > _enemy.ViewAngle / 2f) continue;

            if (!HasLineOfSight(_enemy.Eyes.position, brother.Center.position, brother.gameObject)) continue;

            SetData("targetPos", brother.CharacterPosition);
            return BehaviourState.Success;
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

            if (hit.collider.gameObject == targetPlayer) return true;
        }
        return false;
    }

}
