using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    [SerializeField] PlayerHandler _handler;

    public PlayerHandler Handler => _handler;

    private void Awake()
    {
        Instance = this;
    }

}
