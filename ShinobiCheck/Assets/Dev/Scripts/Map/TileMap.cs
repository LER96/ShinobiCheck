using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class TileMap : MonoBehaviour
{
    [SerializeField] Vector2 _gridSize;
    [SerializeField] GridTile _tilePrefab;
    [SerializeField] Transform _tilesHolder;

    private Camera _cam;
    private GridTile _selected, _previous;
    private GridTile _tile;

    private void Start()
    {
        _cam = Camera.main;
        CreateGrid();
    }

    private void Update()
    {

        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            _tile = hit.collider.GetComponent<GridTile>();
            if (_tile == null) return;

            if (_tile != _previous)
            {
                if (_selected != _tile)
                    _tile.SetMat(TileMatType.Hover);
                if (_previous != null && _selected!=_previous)
                {
                    _previous.SetMat(TileMatType.Regular);
                }
                _previous = _tile;
            }


            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                _tile.SetMat(TileMatType.Selected);
                if (_selected != null && _selected != _previous)
                {
                    _selected.SetMat(TileMatType.Regular);
                }
                _selected = _tile;
                _previous = _tile;
                return;
            }
        }

    }

    void CreateGrid()
    {
        for (int i = 0; i < _gridSize.y; i++)
        {
            for (int j = 0; j < _gridSize.x; j++)
            {
                GridTile _tile= Instantiate(_tilePrefab, _tilesHolder);
                Position pos= new Position(j,i);
                float x = i * _tile.transform.localScale.x;
                float y= j * _tile.transform.localScale.z;
                _tile.transform.position = new Vector3(x, 0, y);
                _tile.SetPositon(pos);
            }
        }
    }


}
