using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

public class Selector : BehaviourNode
{
    public Selector() : base() { }
    public Selector(List<BehaviourNode> children) : base(children) { }

    public override BehaviourState Evalute()
    {
        bool anyChildrenRunnning = false;
        foreach (BehaviourNode child in children)
        {
            switch (child.Evalute())
            {
                case BehaviourState.Failure:
                    continue;
                case BehaviourState.Success:
                    _state = BehaviourState.Success;
                    return _state;
                case BehaviourState.Running:
                    _state= BehaviourState.Running;
                    return _state;
                default:
                    continue;
            }
        }

        _state = BehaviourState.Failure;
        return _state;
    }
}
