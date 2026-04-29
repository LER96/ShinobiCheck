using UnityEngine;
using static EnumHandler;

public class PatrolBehaviour: BehaviourNode
{
    protected TileMap tileMap;

    public PatrolBehaviour()
    {
        tileMap = GameManager.Instance.Map;
    }

    public override BehaviourState Evalute()
    {
        throw new System.NotImplementedException();
    }
}
