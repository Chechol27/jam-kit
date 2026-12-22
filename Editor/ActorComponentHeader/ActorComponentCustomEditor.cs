using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using JamKit.Actors;
using JamKit.Actors.Input;
using JamKit.DI;
using JetBrains.Annotations;
using NUnit.Framework;
using PlasticGui.WorkspaceWindow.QueryViews.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;


[CustomEditor(typeof(ActorComponent), true)]
public class ActorComponentCustomEditor : Editor
{
    [SerializeField] private VisualTreeAsset inspectorHeader;
    [SerializeField] private VisualTreeAsset dependencyItem;
    [SerializeField] private VisualTreeAsset inputDependencyItem;


    class DependencyItemData
    {
        public bool met;
        public string componentTypeName;
        public Type componentType;
    }

    class InputActionData
    {
        public string actionName; // Input action name
        public string methodName;
        public InputRegistrationFlags registrationFlags; 
        public bool met; //Wether the parent actor contains an actor input listener with a compatible action
    }
    
    private List<DependencyItemData> fieldDependencies = new();
    private List<InputActionData> inputDependencies = new();

    private void PopulateFieldDependencyData()
    {
        ActorComponent tg = target as ActorComponent;
        Type t = target.GetType();
        
        var actionableFields = t.GetRuntimeFields().Where(f =>
            f.CustomAttributes.Any(at => at.AttributeType == typeof(FetchActorComponentAttribute)));
        var fields = actionableFields as FieldInfo[] ?? actionableFields.ToArray();
        foreach (var field in fields)
        {
            Component fetchedActorComponentForField = tg.GetActorComponentSlow(field.FieldType);
            DependencyItemData dependencyItemData = new DependencyItemData
            {
                componentTypeName = $"{field.Name} ({field.FieldType.Name})",
                met = fetchedActorComponentForField != null,
                componentType = field.FieldType
            };
            fieldDependencies.Add(dependencyItemData);
        }

        if (inputDependencies.Count > 0)
        {
            fieldDependencies.Add(new()
            {
                componentTypeName = $"implicit ({nameof(ActorInputListener)})",
                met = tg.GetActorComponentSlow(typeof(ActorInputListener)) != null,
                componentType = typeof(ActorInputListener)
            });
        }
    }
    
    private void PopulateInputDependencyData()
    {
        ActorComponent tg = target as ActorComponent;
        Type t = target.GetType();
        var actionableMethods = t.GetRuntimeMethods().Where(mi =>
            mi.CustomAttributes.Any(at => at.AttributeType == typeof(InputActionAttribute)));
        var methodInfos = actionableMethods as MethodInfo[] ?? actionableMethods.ToArray();
        ActorInputListener inputListener = (ActorInputListener)tg.GetActorComponentSlow(typeof(ActorInputListener));
        foreach (var method in methodInfos)
        {
            InputActionAttribute attribute =
                method.GetCustomAttribute<InputActionAttribute>();
            if (attribute == null) continue;
            bool actionAvailable = false;
            if (inputListener != null && inputListener.HasAction(attribute.ActionName))
            {
                actionAvailable = true;
            }

            InputActionData data = new InputActionData
            {
                actionName = attribute.ActionName,
                methodName = method.Name,
                registrationFlags = attribute.RegistrationFlags,
                met = actionAvailable
            };
            inputDependencies.Add(data);
        }
    }
    
    private bool CreateComponentDependencyUI(VisualElement dependencyTabVisualElement)
    {
        if (fieldDependencies.Count == 0)
        {
            dependencyTabVisualElement.Q("vi_no_dependencies_info").style.display = DisplayStyle.Flex;
            return false;
        }
        dependencyTabVisualElement.Q("vi_no_dependencies_info").style.display = DisplayStyle.None;

        VisualElement scrollView = dependencyTabVisualElement.Q("scr_in_dependencies");
        foreach (var data in fieldDependencies)
        {
            VisualElement view = dependencyItem.Instantiate();
            if (data.met)
            {
                view.Q<Image>("img_indicator_false").style.display = DisplayStyle.None;
                view.Q<Image>("img_indicator_true").style.display = DisplayStyle.Flex;
            }
            else
            {
                view.Q<Image>("img_indicator_false").style.display = DisplayStyle.Flex;
                view.Q<Image>("img_indicator_true").style.display = DisplayStyle.None;
            }
            view.Q<Label>("lbl_actor_component_name").text = data.componentTypeName;
            scrollView.Add(view);
        }

        return true;
    }

    private bool CreateInputDependencyUI(VisualElement inputListParent)
    {
        VisualElement noActionsWarningView = inputListParent.Q("vi_no_input_dependencies_info");
        VisualElement noListenerErrorView = inputListParent.Q("vi_no_input_listener_error");
        noActionsWarningView.style.display = DisplayStyle.None;
        noListenerErrorView.style.display = DisplayStyle.None;
        
        if (inputDependencies.Count == 0)
        {
            noActionsWarningView.style.display = DisplayStyle.Flex;
            return false;
        }

        bool inputListenerIsMet =
            fieldDependencies.Any(dep => dep.componentType == typeof(ActorInputListener) && dep.met);
        if (!inputListenerIsMet)
        {
            noListenerErrorView.style.display = DisplayStyle.Flex;
        }

        VisualElement scroll = inputListParent.Q("scr_input_dependencies");
        foreach (var data in inputDependencies)
        {
            VisualElement view = inputDependencyItem.Instantiate();
            if (data.met)
            {
                view.Q<Image>("img_indicator_false").style.display = DisplayStyle.None;
                view.Q<Image>("img_indicator_true").style.display = DisplayStyle.Flex;
            }
            else
            {
                view.Q<Image>("img_indicator_false").style.display = DisplayStyle.Flex;
                view.Q<Image>("img_indicator_true").style.display = DisplayStyle.None;
            }

            view.Q<Label>("lbl_method_name").text = data.methodName;
            view.Q<Label>("lbl_action_name").text = data.actionName;
            scroll.Add(view);
        }

        return true;
    }
    
    public override VisualElement CreateInspectorGUI()
    {
        Assert.IsNotNull(inspectorHeader);
        
        fieldDependencies.Clear();
        PopulateInputDependencyData();
        PopulateFieldDependencyData();
        
        VisualElement root = new VisualElement();
        inspectorHeader.CloneTree(root);
        CreateComponentDependencyUI(root.Q("tab_in_dependencies"));
        CreateInputDependencyUI(root.Q("tab_input_dependencies"));
        

        VisualElement defaultInspector = new VisualElement();
        InspectorElement.FillDefaultInspector(defaultInspector, serializedObject, this);
        root.Add(defaultInspector);
        return root;
    }
}
