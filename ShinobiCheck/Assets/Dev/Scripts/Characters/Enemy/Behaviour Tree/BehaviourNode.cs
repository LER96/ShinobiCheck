using System.Collections.Generic;
using static EnumHandler;

public abstract class BehaviourNode
{
    protected BehaviourState _state;
    protected List<BehaviourNode> children = new List<BehaviourNode>();
    public BehaviourNode parent;

    private Dictionary<string, object> _data = new Dictionary<string, object>();

    public BehaviourNode() { }

    public BehaviourNode(List<BehaviourNode> children)
    {
        foreach (var child in children)
            Attach(child);
    }

    private void Attach(BehaviourNode node)
    {
        node.parent = this;
        children.Add(node);
    }

    public abstract BehaviourState Evalute();

    public void SetData(string key, object value)
    {
        BehaviourNode root = this;
        while (root.parent != null) root = root.parent;
        root._data[key] = value;
    }

    public object GetData(string key)
    {
        BehaviourNode root = this;
        while (root.parent != null) root = root.parent;
        root._data.TryGetValue(key, out var value);
        return value;
    }

    public void ClearData(string key)
    {
        BehaviourNode root = this;
        while (root.parent != null) root = root.parent;
        root._data.Remove(key);
    }
}