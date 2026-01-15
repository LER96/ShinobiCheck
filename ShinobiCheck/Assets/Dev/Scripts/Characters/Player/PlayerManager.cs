using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public static Action PlayerStartTurn;
    public static Action PlayerEndTurn;

    [SerializeField] Player _handler;

    private List<PlayerXpPerLevel> _xps = new List<PlayerXpPerLevel>();

    public Player PlayerCharacter {get=> _handler; set=> _handler=value; }

    private void Awake()
    {
        Instance = this;
    }

    

}
