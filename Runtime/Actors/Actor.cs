using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JamKit.Actors
{
    [DefaultExecutionOrder(-10)]
    public abstract class Actor : MonoBehaviour, IActor, IActorComponentSearcher
    {
        //TODO: Features:
        //   - Child Actor hierarchy
        //   - Actor component registry for lookups and child Actor hierarchy limits -- TO TEST
        //   - Multiple overloads for adding actor components   -- TO TEST
        
        private List<IActor> children = new();
        private Dictionary<Type, List<object>> actorComponents = new ();
        
        public Dictionary<Type, List<object>> ActorComponents => actorComponents;
        
        public TActorComponent GetActorComponent<TActorComponent>() where TActorComponent : class, IActorComponent
        {
            var retVal = actorComponents.GetValueOrDefault(typeof(TActorComponent))?.FirstOrDefault();
            return (TActorComponent)retVal;
        }

        /// <summary>
        /// Cleans up all null components from the component database
        /// </summary>
        /// <typeparam name="TActorComponent">Type of the component that needs cleanup</typeparam>
        public void Tidy<TActorComponent>() where TActorComponent : class, IActorComponent
        {
            actorComponents.GetValueOrDefault(typeof(TActorComponent))?.RemoveAll(t => t == null);
        }

        /// <summary>
        /// Finds all actor components in hierarchy of type TActorComponent
        /// </summary>
        /// <typeparam name="TActorComponent">type of component to query
        /// </typeparam>
        /// <returns>List of actors components cast to TActorComponent</returns>
        public List<TActorComponent> GetActorComponents<TActorComponent>() where TActorComponent : class, IActorComponent
        {
            return actorComponents.GetValueOrDefault(typeof(TActorComponent))?.Cast<TActorComponent>().ToList();
        }
        
        /// <summary>
        /// Registers a new actor component into the actor's registry
        /// </summary>
        /// <param name="keyType">Type of component to be registered</param>
        /// <param name="component">Component reference to be registered</param>
        /// <param name="targetCollection">(optional) registry in which the component will be registered, defaults to actor's internal collection</param>
        /// <returns></returns>
        public bool RegisterActorComponent(Type keyType, object component, Dictionary<Type, List<object>> targetCollection = null)
        {
            targetCollection ??= actorComponents;
            if (!targetCollection.TryGetValue(keyType, out var anonymousList))
            {
                anonymousList = new List<object>();
                targetCollection[keyType] = anonymousList;
            }

            if (!anonymousList.Contains(component))
            {
                anonymousList.Add(component);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Unregisters an actor component from the actor's registry
        /// </summary>
        /// <param name="keyType">type of actor component to be unregistered</param>
        /// <param name="component">object reference of the component to be unregistered</param>
        /// <returns>True if actor component was unregistered successfully, False if not</returns>
        public bool UnregisterActorComponent(Type keyType, object component)
        {
            if (!actorComponents.TryGetValue(keyType, out var list))
            {
                return false;
            }

            return list.Remove(component);
        }

        /// <summary>
        /// Registers and actor component to the actor's internal register
        /// </summary>
        /// <param name="component">object reference of the actor component to be registered</param>
        /// <typeparam name="TActorComponent">Type of the actor component to be registered</typeparam>
        /// <returns>object reference of type TActorComponent of the object regardless of whether it was registered or not</returns>
        public TActorComponent RegisterActorComponent<TActorComponent>(TActorComponent component) where TActorComponent : class, IActorComponent
        {
            Type keyType = typeof(TActorComponent);
            RegisterActorComponent(keyType, component);
            return component;
        }

        
        /// <summary>
        /// TODO: Documentation
        /// </summary>
        /// <param name="actorComponent"></param>
        /// <typeparam name="TActorComponent"></typeparam>
        /// <returns></returns>
        public TActorComponent AddActorComponent<TActorComponent>(TActorComponent actorComponent)
            where TActorComponent : ActorComponent, IActorComponent
        {
            RegisterActorComponent(actorComponent);
            return actorComponent;
        }

        /// <summary>
        /// Registers a collection of actor components living inside a GameObject and inserts said GameObject into the Actor's hierarchy
        /// </summary>
        /// <param name="actorModule">The GameObject to which a collection of actor components is attached</param>
        /// <param name="result">A registry of all the actor components that were registered to the actor's registry</param>
        /// <param name="keepTransforms">Keep actorModule's original world position</param>
        public  void DockActorModule(GameObject actorModule, Dictionary<Type, List<object>> result = null, 
            bool keepTransforms = false)
        {
            IActorComponent[] actorComponents = actorModule.GetComponents<IActorComponent>();
            if (actorComponents == null || actorComponents.Length == 0)
            {
                return;
            }
            
            foreach (IActorComponent actorComponent in actorComponents)
            {
                Type actorComponentType = actorComponent.GetType();
                RegisterActorComponent(actorComponentType, actorComponent);
                if (result == null) continue;
                if (!result.TryGetValue(actorComponentType, out List<object> list))
                {
                    list = new List<object>();
                    result[actorComponentType] = list;
                }
                list.Add(actorComponent);
            }
            actorModule.transform.SetParent(transform, keepTransforms);
        }

        /// <summary>
        /// Discovers all actor components and children actors inside this hierarchy
        /// </summary>
        /// <param name="result">collection in which all components are going to be registered</param>
        public void DiscoverHierarchy(Dictionary<Type, List<object>> result)
        {
            Stack<Transform> stack = new();
            stack.Push(transform);
            foreach (IActorComponentInitializeTarget actorComponent in GetComponents<IActorComponentInitializeTarget>())
            {
                actorComponent.Initialize(this);
                RegisterActorComponent(actorComponent.GetType(), actorComponent, result);
            }
            while (stack.Count > 0)
            {
                Transform current = stack.Pop();
                
                for (int i = current.childCount - 1; i >= 0; i--)
                {
                    Transform child = current.GetChild(i);
                    if (child.TryGetComponent(out IActor childActor))
                    {
                        if (!children.Contains(childActor))
                        {
                            children.Add(childActor);
                        }

                        continue;
                    }
                    if (child.TryGetComponent(out IActorComponentInitializeTarget actorComponent))
                    {
                        actorComponent.Initialize(this);
                        RegisterActorComponent(actorComponent.GetType(), actorComponent, result);
                    }
                    stack.Push(child);
                }
            }
            
            foreach (IActorComponentInitializeTarget actorComponent in GetComponentsInChildren<IActorComponentInitializeTarget>())
            {
                actorComponent.Initialize(this);
                RegisterActorComponent(actorComponent.GetType(), actorComponent, result);
            }
        }
        
        protected virtual void Awake()
        {
            actorComponents.Clear();
            DiscoverHierarchy(actorComponents);
        }

        public Component SearchActorComponent(Type actorComponentType)
        {
            return GetComponentInChildren(actorComponentType);
        }
    }
}
