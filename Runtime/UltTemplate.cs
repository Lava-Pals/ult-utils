using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UltEvents;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using Object = UnityEngine.Object;

namespace LavaPals.UltUtils
{
    public class UltTemplate : MonoBehaviour
    {
        public UltEvent ultEvent;
        public List<Object> references = new();

        public void CreateFromEvent(UltEventBase u, bool saveConfiguration)
        {
            ultEvent ??= new UltEvent();

            references.Clear();

            ultEvent.CopyFrom(u);
            Dictionary<Object, Object> dict = new Dictionary<Object, Object>();
            foreach(PersistentCall call in ultEvent.PersistentCallsList)
            {
                if(call.Target is Component c)
                {
                    if (references.Contains(c))
                        continue;
                    Component copy;
                    if (!dict.ContainsKey(c))
                    {
                        var go = new GameObject($"{c.name} ({c.GetType().Name})");
                        go.transform.parent = transform;

                        if (saveConfiguration)
                        {
                            copy = DuplicateComponent(c, go);
                        }
                        else
                        {
                            copy = go.AddComponent(c.GetType());
                        }
                        dict[c] = copy;
                    }
                    else
                        copy = (Component)dict[c];

                    SwapReference(ultEvent, c, copy);
                    references.Add(copy);
                }
                else if (call.Target is GameObject obj)
                {
                    if (references.Contains(obj))
                        continue;
                    GameObject copy;
                    if (!dict.ContainsKey(obj))
                    {
                        var go = new GameObject(obj.name);
                        go.transform.parent = transform;
                        copy = go;
                        dict[obj] = go;
                    }
                    else
                        copy = (GameObject)dict[obj];

                    SwapReference(ultEvent, obj, copy);
                    references.Add(copy);
                }
            }
        }
#if UNITY_EDITOR
        public bool Save(out UltTemplate template)
        {
            if (!Directory.Exists("Assets/UltUtils"))
                AssetDatabase.CreateFolder("Assets", "UltUtils");
            if(!Directory.Exists("Assets/UltUtils/Templates"))
                AssetDatabase.CreateFolder("Assets/UltUtils", "Templates");
            string localPath = "Assets/UltUtils/Templates/" + gameObject.name + ".prefab";

            var go = PrefabUtility.SaveAsPrefabAsset(gameObject, localPath, out bool prefabSuccess);

            if (prefabSuccess == true)
            {
                DestroyImmediate(gameObject);
                template = go.GetComponent<UltTemplate>();
                return true;
            }
            template = null;
            return false;
            

        }
#endif
        private static void SwapTarget(PersistentCall call, Object target)
        {
            typeof(PersistentCall).GetField("_Target", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(call, target);
        }
        private static Component DuplicateComponent(Component original, GameObject obj)
        {
            Type type = original.GetType();

            Component copy = obj.AddComponent(type);

            string json = JsonUtility.ToJson(original);
            JsonUtility.FromJsonOverwrite(json, copy);

            return copy;
        }

        public static void SwapReference(UltEventBase u, Object originalObject, Object newObject)
        {
            if (u == null) return;
            foreach (PersistentCall call in u.PersistentCallsList)
            {
                if (call.Target == originalObject)
                {
                    SwapTarget(call, newObject);
                }
            }
        }
    }
}
