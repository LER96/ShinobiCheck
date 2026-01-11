using System;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public static Action PlayerStartTurn;
    public static Action PlayerEndTurn;

    [SerializeField] Player _handler;

    public Player Handler {get=> _handler; set=> _handler = value; }

    private void Awake()
    {
        Instance = this;
    }

}
