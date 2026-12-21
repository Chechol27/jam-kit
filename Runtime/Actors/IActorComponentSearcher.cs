
using System;
using UnityEngine;

namespace JamKit.Actors
{
    public interface IActorComponentSearcher
    {
        Component SearchActorComponent(Type actorComponentType);
    }
}