using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

public class Sequence : BehaviourNode
{
    public Sequence(): base() { }
    public Sequence(List<BehaviourNode> children): base(children) { }



    public override BehaviourState Evalute()
    {
        bool anyChildrenRunnning = false;
        foreach (BehaviourNode child in children)
        {
            switch (child.Evalute())
            {
                case BehaviourState.Failure:
                    _state = BehaviourState.Failure;
                    return _state;
                case BehaviourState.Success:
                    continue;
                case BehaviourState.Running:
                    anyChildrenRunnning = true;
                    continue;
                default:
                    _state = BehaviourState.Success;
                    break;
            }
        }

        _state = anyChildrenRunnning ? BehaviourState.Running : BehaviourState.Success;
        return _state;
    }
}
