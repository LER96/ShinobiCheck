using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class EnemyBT : BehaviourTree
{
    private BaseEnemy _enemy;
    private BehaviourNode _patrolTree;
    private BehaviourNode _suspicionTree;
    private BehaviourNode _combatTree;

    private EnemyState _currentState = EnemyState.Patrol;
    public EnemyState CurrentState => _currentState;

    // Awake, so he can be warned on the same frame he is spawned.
    private void Awake()
    {
        _enemy = GetComponent<BaseEnemy>();
        _patrolTree    = BuildPatrolTree();
        _suspicionTree = BuildSuspicionTree();
        _combatTree    = BuildCombatTree();
        _root = _patrolTree;
    }

    public void ExecuteTurn() => _root?.Evalute();

    public void SetState(EnemyState state)
    {
        if (_currentState == state) return;
        _currentState = state;

        _root = state switch
        {
            EnemyState.Patrol    => _patrolTree,
            EnemyState.Suspicion => _suspicionTree,
            EnemyState.Combat    => _combatTree,
            _                    => _patrolTree
        };

        Debug.Log($"[BT] {_enemy.gameObject.name} → {state}");
    }
    
    protected override BehaviourNode SetupTree() => BuildPatrolTree();

    private BehaviourNode BuildPatrolTree()
    {
        return new Selector(new List<BehaviourNode>
        {
            new Sequence(new List<BehaviourNode>
            {
                new TaskPatrol(_enemy)
            })
        });
    }

    private BehaviourNode BuildSuspicionTree()
    {
        return new Selector(new List<BehaviourNode>
        {
            new Sequence(new List<BehaviourNode>
            {
                new TaskMoveToLastKnown(_enemy),
            }),
            new Sequence(new List<BehaviourNode>
            {
                new TaskSearch(_enemy),
            })
        });
    }

    private BehaviourNode BuildCombatTree()
    {
        return new Selector(new List<BehaviourNode>
        {
            new Sequence(new List<BehaviourNode>
            {
                new CheckPlayerInAttackRange(_enemy),
                new TaskAttackPlayer(_enemy)
            }),
            new Sequence(new List<BehaviourNode>
            {
                new TaskMoveToTarget(_enemy)
            })
        });
    }
}