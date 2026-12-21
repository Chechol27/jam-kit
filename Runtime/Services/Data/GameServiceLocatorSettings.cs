using System;
using UnityEngine;

/// <summary>
/// Preloaded Asset for game services configuration.
/// Specifies game service initialization pipeline in a way dependencies are met and provides inisght of how the game
/// systems are created.
/// </summary>
[CreateAssetMenu(fileName = "GameServicesConfig", menuName = "Scriptable Objects/GameServicesConfig")]
public class GameServiceLocatorSettings : ScriptableObject
{
    private static GameServiceLocatorSettings instance;

    public static GameServiceLocatorSettings Instance => instance;
    
    private void SortServices()
    {
        
    }

    private void OnEnable()
    {
        instance = this;
    }

    [SerializeField] private GameServiceSettings[] services;

    public GameServiceSettings[] Services => services;
}
