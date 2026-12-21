using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using JamKit.Actors;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CustomActorHeader
{
    private static bool mainFoldout;
    private static Dictionary<Type, List<object>> allActorComponents = new();
    private static string searchComponentText;
    private static ActorComponentTable table;

    private struct ActorComponentQuery
    {
        public string[] gameObjectNames;
        public string[] typeNames;
        public bool Valid => gameObjectNames is { Length: > 0 } || typeNames is { Length: > 0 };
    }

    static CustomActorHeader()
    {
        Editor.finishedDefaultHeaderGUI += OnPostHeaderGUI;
        table = new();
    }

    private static Dictionary<Type, List<object>> GetClassifiedActorComponents(ActorComponentQuery query)
    {
        Dictionary<Type, List<object>> ret = new(allActorComponents);
        if (query.typeNames is { Length: > 0 })
        {
            Dictionary<Type, List<object>> operatingCollection = new(ret);
            ret.Clear();
            foreach (KeyValuePair<Type, List<object>> keyValuePair in operatingCollection)
            {
                foreach (string queryTypeName in query.typeNames)
                {
                    if (queryTypeName.Contains(keyValuePair.Key.Name))
                    {
                        ret.Add(keyValuePair.Key, keyValuePair.Value);
                    }
                }
            }
        }


        if (query.gameObjectNames is { Length: > 0 })
        {
            Dictionary<Type, List<object>> operatingCollection = new(ret);
            ret.Clear();
            foreach (KeyValuePair<Type, List<object>> keyValuePair in operatingCollection)
            {
                List<ActorComponent> actorComponents = keyValuePair.Value.Select(ob => (ActorComponent)ob).ToList();
                foreach (ActorComponent ac in actorComponents)
                {
                    foreach (string gameObjectName in query.gameObjectNames)
                    {
                        if (gameObjectName == ac.gameObject.name)
                        {
                            if (!ret.ContainsKey(keyValuePair.Key))
                            {
                                ret[keyValuePair.Key] = new List<object>();
                            }

                            ret[keyValuePair.Key].Add(ac);
                        }
                    }
                }
            }
        }

        return ret;
    }

    private static ActorComponentQuery ParseQuery(string rawText)
    {
        ActorComponentQuery ret = new();
        if (string.IsNullOrEmpty(rawText))
        {
            return ret;
        }
        Regex gameObjectRegex = new ("(?i)go:\\s*([a-zA-Z]+(?:\\s*,\\s*[a-zA-Z]+)*)");
        Regex typeRegex = new("(?i)t:\\s*([a-zA-Z]+(?:\\s*,\\s*[a-zA-Z]+)*)");

        Match goMatch = gameObjectRegex.Match(rawText);
        Match typeMatch = typeRegex.Match(rawText);
        
        string goMatchString = goMatch.Groups[1].Value;
        string typeMatchString = typeMatch.Groups[1].Value;
        
        ret.gameObjectNames = goMatch.Groups[1].Success ? goMatchString.Split(",") : null;
        ret.typeNames = typeMatch.Groups[1].Success ? typeMatchString.Split(",") : null;
        return ret;
    }
    
    //TODO: Implement Search
    
    private static void OnPostHeaderGUI(Editor editor)
    {
        if (editor.target is not GameObject go)
            return;
        if(!go.TryGetComponent(out Actor actor))
            return;

        allActorComponents.Clear();
        GUIStyle headerLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal =
            {
                textColor = Color.white
            }
        };

        GUIStyle searchBoxStyle = new GUIStyle(GUI.skin.textField)
        {
            alignment = TextAnchor.MiddleLeft
        };
        GUILayout.Space(10);
        GUILayout.BeginHorizontal();
        GUIContent searchFieldLabelContent = new($"Actor ({actor.GetType()})",
            "go: for searching gameObjects\nt: for searching types");
        GUILayout.Label(searchFieldLabelContent, headerLabel);
        GUIContent searchFieldContent = new GUIContent("", "");
        float originalLabelWidth = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = 0;
        searchComponentText = EditorGUILayout.TextField(searchFieldContent, searchComponentText,searchBoxStyle, GUILayout.Height(20));
        EditorGUIUtility.labelWidth = originalLabelWidth;
        GUILayout.EndHorizontal();

        ActorComponentQuery query = ParseQuery(searchComponentText);
        actor.DiscoverHierarchy(allActorComponents);
        Dictionary<Type, List<object>> queriedResult = allActorComponents;
        if (query.Valid)
        {
            queriedResult = GetClassifiedActorComponents(query);
        }
        
        table.SetDictionary(queriedResult);
        EditorGUI.indentLevel++;
        table.Draw();
        EditorGUI.indentLevel--;
    }
}
