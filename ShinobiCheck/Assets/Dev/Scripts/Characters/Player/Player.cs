using DG.Tweening;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static EnumHandler;

public class Player : Character
{
    private PlayerSO _data;

    //Leveling

    /*private int _currentLevel;
    private int _currentXP;
    private int _skillPoints;*/
    private int _radarRadius;
    private int _xpToNextLevel;
    private List<PlayerXpPerLevel> _xps= new List<PlayerXpPerLevel>();

    public int RadarRadius { get => _radarRadius; set=> _radarRadius = value; }
    public int CurrentLevel { get => _data.currentLevel/*_currentLevel*/; set=> _data.currentLevel=value; }
    public int CurrentXP { get => _data.currentXP; set=> _data.currentXP=value; }
    public int SkillPoints {get=> _data.SkillPoints; set=> _data.SkillPoints=value; }

    protected override void Start()
    {
        //GameManager.OnPlayerLeveledUp += Rebuild;
        PlayerManager.Instance.PlayerCharacter = this;
        base.Start();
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
            if (skill.effect != null) skill.effect.Apply(this);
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
        UseEnergy(1);
        StartCoroutine(TurnDelay());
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
            transform.DOJump(tile.transform.position, 3, 1, .5f).OnComplete(() => ReachedDestination());
        }
        else
            PassTurn();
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
        GameManager.Instance.Map.UpdateVisibility(_currentTile.TilePositionInt, _data.RadarRadius);
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        GameManager.NPCTurn?.Invoke();
    }

}

