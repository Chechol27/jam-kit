using System;
using System.Collections.Generic;
using JamKit.Actors;
using UnityEditor;
using UnityEngine;

public class ActorComponentTable
{
    private Dictionary<Type, List<object>> components;

    private GUIStyle typeInfoStyle;
    private GUIStyle gameObjectNameStyle;
    private bool componentsFoldout;
    public void SetDictionary(Dictionary<Type, List<object>> components)
    {
        this.components = components;
        typeInfoStyle = new()
        {
            fontStyle = FontStyle.Bold,
            normal =
            {
                textColor = new Color(.5f,.5f,.5f,1f)
            }
        };
        gameObjectNameStyle = new()
        {
            alignment = TextAnchor.LowerRight,
            fontSize = 10,
            normal =
            {
                textColor = new Color(.4f, .4f, .4f, 1f)
            }
        };
    }

    private void DrawRecord(Type type, object comp)
    {
        GameObject componentObject = ((ActorComponent)comp).gameObject;
        string gameObjectName = componentObject.name;
        GUILayout.Box("", GUILayout.Height(2), GUILayout.ExpandWidth(true));
        GUILayout.BeginHorizontal();
        GUILayout.Space(30);
        GUILayout.Label(type.Name, typeInfoStyle);
        GUILayout.Label(gameObjectName, gameObjectNameStyle);
        if (GUILayout.Button("→", GUILayout.Width(20)))
        {
            EditorGUIUtility.PingObject(componentObject);
        }        
        GUILayout.EndHorizontal();
        GUILayout.Box("", GUILayout.Height(2), GUILayout.ExpandWidth(true));
    }

    public void Draw()
    {
        bool prevHierarchyMode = EditorGUIUtility.hierarchyMode;
        EditorGUIUtility.hierarchyMode = false;
        componentsFoldout = EditorGUILayout.Foldout(componentsFoldout, "Components", true);
        if (componentsFoldout)
        {
            foreach (KeyValuePair<Type, List<object>> keyValuePair in components)
            {
                foreach (object obj in keyValuePair.Value)
                {

                    DrawRecord(keyValuePair.Key, obj);
                }
            }
        }

        EditorGUIUtility.hierarchyMode = prevHierarchyMode;
    }
}
