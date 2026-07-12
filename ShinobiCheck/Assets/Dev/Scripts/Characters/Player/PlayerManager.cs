using System;
using System.Collections.Generic;
using Unity;
using UnityEngine;
using static Constants;

public class PlayerManager : MonoBehaviour, IPlayerService
{
    [SerializeField] private Player _handler;
    public Player PlayerCharacter { get => _handler; set => _handler = value; }

    private void Awake()
    {
        ServiceLocator.Register<IPlayerService>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IPlayerService>();
    }
}
