using System;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public static Action PlayerStartTurn;
    public static Action PlayerEndTurn;

    [SerializeField] Player _handler;

    public Player Handler => _handler;

    private void Awake()
    {
        Instance = this;
    }

}
