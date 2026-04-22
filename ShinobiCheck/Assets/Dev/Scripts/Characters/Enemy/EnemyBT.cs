using System.Collections.Generic;
using UnityEngine;

public class EnemyBT : BehaviourTree
{
    private BaseEnemy _enemy;

    protected override void Start()
    {
        _enemy = GetComponent<BaseEnemy>();
        _root = SetupTree();
    }

    public void ExecuteTurn() => _root.Evalute();

    protected override BehaviourNode SetupTree()
    {
        Sequence directAttack = new Sequence(new List<BehaviourNode> {
        new CheckPlayerInAttackRange(_enemy),
        new TaskAttackPlayer(_enemy)
    });

        Selector movementSelector = new Selector(new List<BehaviourNode> {
        
        new Sequence(new List<BehaviourNode> {
            new CheckNextStepOccupied(_enemy),
            new TaskAttackPlayer(_enemy)
        }),

        new Selector(new List<BehaviourNode> {
            new Sequence(new List<BehaviourNode> { new CheckPlayerInVision(_enemy), new TaskMoveToTarget(_enemy) }),
            new Sequence(new List<BehaviourNode> { new TaskPatrol(_enemy) })
        })
    });

        return new Selector(new List<BehaviourNode> { directAttack, movementSelector });
    }

    //protected override BehaviourNode SetupTree()
    //{
    //    Sequence attackSeq = new Sequence(new List<BehaviourNode> {
    //        new CheckPlayerInAttackRange(_enemy),
    //        new TaskAttackPlayer(_enemy)         
    //    });

    //    Sequence chaseSeq = new Sequence(new List<BehaviourNode> {
    //        new CheckPlayerInVision(_enemy),
    //        new TaskMoveToTarget(_enemy)
    //    });

    //    Sequence patrolSeq = new Sequence(new List<BehaviourNode> {
    //    new TaskPatrol(_enemy)
    //});

    //    return new Selector(new List<BehaviourNode> {
    //    attackSeq,
    //    chaseSeq,
    //    patrolSeq
    //});
    //}
}
