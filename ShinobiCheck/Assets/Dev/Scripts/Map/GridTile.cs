using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public class GridTile : MonoBehaviour
{
    //[SerializeField] Vector2 _position;
    [SerializeField] MMF_Player _tileEffect;
    [SerializeField] private TileMatType _type;

    [Header("Material")]
    [SerializeField] MeshRenderer _tileMat;
    [SerializeField] Material _pressableMat, _unpressableMat,_hoverMat, _selectedMat;

    private Position _position;

    public MMF_Player Effect=> _tileEffect;
    public TileMatType TileType => _type;
    public Position TilePosition => _position;


    public void SetPositon(Position pos)
    {
        _position = pos;//new Vector2(pos.X,pos.Y);
    }

    public string TileToString()
    {
        return $"{_position.ToString()}";
    }


    public void SetMat(TileMatType mat)
    {
        _type = mat;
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
        }
    }
}
