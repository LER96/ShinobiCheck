using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;
using static UnityEngine.Rendering.DebugUI;

public abstract class BehaviourNode 
{
    public BehaviourNode parent;
    protected BehaviourState _state;
    protected List<BehaviourNode> children= new List<BehaviourNode>();

    protected Dictionary<string, object> _dataContext= new Dictionary<string, object>();

    public BehaviourNode()
    {
        parent = null;
    }

    public BehaviourNode(List<BehaviourNode> children)
    {
        foreach(BehaviourNode child in children)
            Attach(child);
    }
    

    private void Attach(BehaviourNode node)
    {
        node.parent = this;
        children.Add(node);
    }

    public virtual BehaviourState Evalute() => BehaviourState.Failure;

    public void SetData(string key, object value)
    {
        BehaviourNode node = this;
        while (node.parent != null)
        {
            node = node.parent;
        }

        node._dataContext[key] = value;
    }

    public object GetData(string key)
    {
        object value = null;

        if(_dataContext.TryGetValue(key,out value))
            return value;

        BehaviourNode node = parent;
        while (node != null)
        {
            value= node.GetData(key);
            if(value != null) return value;
            node = node.parent;
        }
        return null;
    }

    public bool ClearData(string key)
    {
        if(_dataContext.ContainsKey(key))
        {
            _dataContext.Remove(key);
            return true;
        }

        BehaviourNode node = parent;
        while (node != null)
        {
            bool cleared = node.ClearData(key);
            if (cleared) return true;
            node = node.parent;
        }
        return false;
    }
}
