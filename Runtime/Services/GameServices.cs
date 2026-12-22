using System;
using System.Collections.Generic;
using Unity.Android.Gradle;
using Unity.Android.Gradle.Manifest;
using UnityEngine;

public class GameServices : MonoBehaviour
{
    private static Dictionary<Type, IGameService> services = new Dictionary<Type, IGameService>();

    private static GameServices instance;
    
    /// <summary>
    /// Direct Initialization method, the user needs to know what type of service needs to be initialized
    /// </summary>
    /// <param name="dependencies"></param>
    /// <typeparam name="TService"></typeparam>
    /// <typeparam name="TDeps"></typeparam>
    private bool InitializeService<TService>() where TService : Component, IGameService
    {
        Type type = typeof(TService);
        GameObject go = new GameObject(type.Name.ToUpper());
        DontDestroyOnLoad(go);
        TService service = go.AddComponent<TService>();
        services[typeof(TService)] = service;
        if(service is IInitializeGameService initGameService)
            initGameService.Init();
        return true;
    }

    private void Create()
    {
        
    }
    
    private static void InitializeInstance(bool ignoreExisting = false)
    {
        if (instance == null || ignoreExisting)
        {
            GameObject go = new GameObject("GAME_SERVICES");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameServices>();
        }
    }
    
    
    
    public static TService Get<TService>() where TService : Component, IGameService
    {
        return null;
    }
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        InitializeInstance();
    }
    
    public static GameServices Instance
    {
        get
        {
            InitializeInstance();
            return instance;
        }
    }

    public void Inject((Type, object)[] dependencyData)
    {
        throw new NotImplementedException();
    }
}