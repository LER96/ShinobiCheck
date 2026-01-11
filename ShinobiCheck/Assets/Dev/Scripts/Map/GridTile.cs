using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public class GridTile : MonoBehaviour
{
    [SerializeField] MMF_Player _tileEffect;

    [Header("Material")]
    [SerializeField] MeshRenderer _tileMat;
    [SerializeField] Material _pressableMat, _unpressableMat,_hoverMat, _selectedMat, _occupied;


    private int hCost, gCost;
    private bool _walkable;
    private TileMatType _type;
    private Position _position;
    private Character _characterOn;
    private GridTile _parent;

    public int H => hCost;
    public int G => gCost;
    public int F => hCost + gCost;

    public bool Walkable{get=> _walkable; set=> _walkable = value; }
    public MMF_Player Effect=> _tileEffect;
    public TileMatType TileType => _type;
    public Position TilePosition => _position;
    public Character CharacterTile{get=> _characterOn; set=> _characterOn = value; }
    public GridTile Parent {get=> _parent; set=> _parent = value; }

    public void SetTile(TileMatType type, Position position)
    {
        _position = position;
        SetMat(type);
    }

    public void SetPositon(Position pos)
    {
        _position = pos;
    }

    public string TileToString()
    {
        return $"{_position.ToString()}";
    }


    public void SetMat(TileMatType mat)
    {
        _type = mat;
        _walkable = true;
        switch (mat)
        {
            case TileMatType.Active:
                _tileMat.material = _pressableMat;
                break;
            case TileMatType.Inactive:
                _tileMat.material= _unpressableMat;
                break;
            case TileMatType.Hover:
                _tileMat.material = _hoverMat;
                break;
            case TileMatType.Selected:
                _tileMat.material = _selectedMat;
                break;
            case TileMatType.Occupied:
                _tileMat.material = _occupied;
                _walkable = false;
                break;
        }
    }

    public bool ComapreTile(Position a)
    {
        return _position.Equals(a);
    }

    public bool ComapreTile(Vector2Int a)
    {
        Position _a= new Position(a.x, a.y);
        return _position.Equals(_a);
    }
}
