using DG.Tweening;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using static EnumHandler;

public class Player : Character
{
    private PlayerSO _data;

    //Leveling
    [SerializeField] private int _radarRadius;
    [SerializeField] private int _xpToNextLevel;
    private List<PlayerXpPerLevel> _xps= new List<PlayerXpPerLevel>();

    public PlayerSO PlayerData => _data;
    public int RadarRadius { get => _radarRadius; set=> _radarRadius = value; }
    public int CurrentLevel { get => _data.currentLevel; set=> _data.currentLevel=value; }
    public int CurrentXP { get => _data.currentXP; set=> _data.currentXP=value; }
    public int SkillPoints {get=> _data.SkillPoints; set=> _data.SkillPoints=value; }

    protected override void Start()
    {
        //GameManager.OnPlayerLeveledUp += Rebuild;
        PlayerManager.Instance.PlayerCharacter = this;
        base.Start();
        //SetData();
    }

    protected override void SetData()
    {
        _data = (PlayerSO)_characterData;
        if (_data == null) return;
        _xps = _data.XpPerLevels;
        _xpToNextLevel = _xps[CurrentLevel-1].xp;
        _radarRadius = _data.RadarRadius;
        base.SetData();

        foreach (SkillNodeSO skill in _data.SkillsCollected)
        {
            if (skill.effect != null)
            {
                skill.effect.Apply(this);
            }
        }
    }

    public void AddXP(int amount)
    {
        CurrentXP += amount;
        if (CurrentXP >= _xpToNextLevel)
        {
            LevelUp();
        }
    }

    private void LevelUp()
    {
        CurrentLevel++;
        CurrentXP -= _xpToNextLevel;
        SkillPoints++;

        GameManager.OnPlayerLeveledUp?.Invoke();
    }

    public void Rebuild()
    {
        SetData();
    }

    public void PassTurn()
    {
        StartCoroutine(TurnDelay());
    }

    public void ActivateMoveableSkils()
    {
        foreach(SkillNodeSO skill in _data.SkillsCollected)
        {
            if(skill.effect is MobilityEffectSO)
            {
                MobilityEffectSO mobility= (MobilityEffectSO)skill.effect;
                if (mobility != null)
                    mobility.Apply(this);
            }
        }
    }

    protected override void SetMoveable(List<GridTile> tiles)
    {
        _moveableTile.Clear();
        for (int i = 0; i < tiles.Count; i++)
        {
            _moveableTile.Add(tiles[i]);
            tiles[i].SetMat(TileType.Active);
        }
    }

    public override void MoveTo(GridTile tile)
    {
        if (UseEnergy(-1))
        {
            _currentTile = tile;
            _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
            RotateTowards();
            if (_currentTile.CharacterTile is BaseEnemy)
            {
                _animationHandler.PlayAnimation("Attack");
            }
            else
                _animationHandler.PlayAnimation("Roll");
            //transform.DOMove(_currentTile.transform.position, 1f).OnComplete(() => ReachedDestination());
            //transform.DOJump(tile.transform.position, 3, 1, .5f).OnComplete(() => ReachedDestination());
        }
        else
            PassTurn();
    }

    void RotateTowards()
    {
        Vector3 dir = _currentTile.transform.position - transform.position;
        float _angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Quaternion desireRotation = Quaternion.Euler(0, _angle, 0);
        _characterBody.transform.DORotateQuaternion(desireRotation, .3f);
    }

    public void MoveToTile(float duration)
    {
        transform.DOMove(_currentTile.transform.position, duration).OnComplete(() => ReachedDestination());
    }

    public void Attack() 
    {
        ApplyDamage(_damage);
    }

    public override void ApplyDamage(float damage)
    {
        base.ApplyDamage(damage);
    }

    private void ReachedDestination()
    {
        if (_currentTile.CharacterTile is BaseEnemy)
        {
            BaseEnemy enemy = (BaseEnemy)_currentTile.CharacterTile;
            enemy.TakeDamage(0);
        }

        if (_currentEnergy == 0)
            PassTurn();
        else
        {
            GameManager.Instance.Map.SetBoard();
        }
    }

    protected override void SetCharacterPos(GridTile tile)
    {
        base.SetCharacterPos(tile);
        //GameManager.Instance.Map.UpdateVisibility(_currentTile.TilePositionInt, _data.RadarRadius);
    }

    public void UpdateVisible()
    {
        GameManager.Instance.Map.UpdateVisibility(_currentTile.TilePositionInt, _radarRadius);
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        UseEnergy(1); 
        GameManager.NPCTurn?.Invoke();
    }

}

