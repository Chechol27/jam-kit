using System.Collections.Generic;
using JamKit.DI;
using UnityEngine;


public partial class ScoreServiceExample : MonoBehaviour, IGameService
{
    [FetchService] PlayerRegistryServiceExample playerRegistry;
    private Dictionary<int, int> playerScores;
    
    public bool Init()
    {

        return true;
    }
}
