using UnityEngine;
using static EnumHandler;

public class CheckPlayerInVision : BehaviourNode
{
    private BaseEnemy _enemy;
    public CheckPlayerInVision(BaseEnemy enemy) => _enemy = enemy;

    public override BehaviourState Evalute() 
    {
        var player = PlayerManager.Instance.PlayerCharacter;
        float dist = Vector2Int.Distance(_enemy.CharacterPosition, player.CharacterPosition);
        
        if (dist <= _enemy.VisionRange) 
        {
            SetData("targetPos", player.CharacterPosition); // Save for the next node
            return BehaviourState.Success;
        }
        return BehaviourState.Failure;
    }
}
