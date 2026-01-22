using UnityEngine;
using System.Collections.Generic;
using static EnumHandler;
using static BehaviourNode;
public abstract class BehaviourTree : MonoBehaviour
{
    protected BehaviourNode _root = null;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected virtual void Start()
    {

    }

    // Update is called once per frame
    //void Update()
    //{
    //    if (_root != null)
    //        _root.Evalute();
    //}

    protected abstract BehaviourNode SetupTree();
}
