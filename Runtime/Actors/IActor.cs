using JamKit.Actors;
using UnityEngine;

namespace JamKit.Actors
{
    public interface IActor
    {
        public TComponent GetActorComponent<TComponent>() where TComponent : class, IActorComponent;
    }
}
