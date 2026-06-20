using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

public class EnemyBT : BehaviourTree
{
    private BaseEnemy _enemy;

    protected override void Start()
    {
        _enemy = GetComponent<BaseEnemy>();
        _root = SetupTree();
    }

    // Returns the result so the caller can end the turn if no branch acted.
    public BehaviourState ExecuteTurn() => _root.Evalute();

    protected override BehaviourNode SetupTree()
    {
        // 1. ATTACK BRANCH: If in range, attack.
        Sequence attackSeq = new Sequence(new List<BehaviourNode> {
            new CheckPlayerInAttackRange(_enemy), // Create this similarly to VisionCheck
            new TaskAttackPlayer(_enemy)          // Calls _enemy.PerformAttack()
        });

        // 2. CHASE BRANCH: If seen, move closer.
        Sequence chaseSeq = new Sequence(new List<BehaviourNode> {
            new CheckPlayerInVision(_enemy),
            new TaskMoveToTarget(_enemy)         // Uses GetData("targetPos")
        });

        // 3. PATROL BRANCH: Otherwise, walk waypoints.
        Sequence patrolSeq = new Sequence(new List<BehaviourNode> {
            new TaskPatrol(_enemy)
        });

        // ROOT: Prioritize Attack > Chase > Patrol
        return new Selector(new List<BehaviourNode> { attackSeq, chaseSeq, patrolSeq });
    }
}
