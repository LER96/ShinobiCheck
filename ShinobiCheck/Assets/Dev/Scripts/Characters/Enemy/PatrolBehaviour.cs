using UnityEngine;
using static Constants;

public class PatrolBehaviour: BehaviourNode
{
    protected TileMap tileMap;

    public PatrolBehaviour()
    {
        tileMap = ServiceLocator.Get<TileMap>();
    }

    public override BehaviourState Evalute()
    {
        throw new System.NotImplementedException();
    }
}
