using System;
using UnityEngine;

namespace JamKit.Actors
{
    public interface IActorComponent
    {
        TComponent GetActorComponent<TComponent>() where TComponent : class, IActorComponent;
    }
    
    internal interface IActorComponentInitializeTarget
    {
        void Initialize(IActor owningActor);
    }
    
    public abstract class ActorComponent : MonoBehaviour, IActorComponent, IActorComponentInitializeTarget
    {
        [HideInInspector] [field: SerializeField] protected IActor actor;

        
        public TComponent GetActorComponent<TComponent>() where TComponent : class, IActorComponent
        {
            return actor.GetActorComponent<TComponent>();
        }
        
        public Component GetActorComponentSlow(Type actorComponentType)
        {
            Transform parent = transform;
            IActorComponentSearcher searcher = null;
            while (parent != null)
            {
                if (parent.TryGetComponent(out searcher))
                {
                    break;
                }

                parent = parent.parent;
            }
            if (searcher == null) return null;
            return searcher.SearchActorComponent(actorComponentType);
        }

        void IActorComponentInitializeTarget.Initialize(IActor owningActor)
        {
            actor = owningActor;
        }

        protected virtual void OnDestroy()
        {
            if(actor is Actor concreteActor)
                concreteActor?.UnregisterActorComponent(GetType(), this);
        }

        public IActor Actor => actor;
    }
}
