#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LavaPals.UltUtils;
using UltEvents;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LavaPals.Editor
{
    public class TemplateAssigner : EditorWindow
    {
        public UltTemplateList templatelist;
        public UltEventBase ultEvent;

        private Vector2 scroll;

        private int selectedOption;
        List<string> options = new List<string>();

        private List<Object> newReferences = new();

        bool loaded;

        public static void ShowWizard(UltEventBase ultEvent)
        {
            var window = CreateInstance<TemplateAssigner>();



            window.titleContent = new GUIContent("Template Assigner");
            window.position = new Rect(
                Screen.width / 2f,
                Screen.height / 2f,
                600,
                240
            );

            window.ultEvent = ultEvent;

            window.ShowUtility();
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            templatelist = (UltTemplateList)EditorGUILayout.ObjectField(
                "Template List",
                templatelist,
                typeof(UltTemplateList),
                true
            );
            if ((EditorGUI.EndChangeCheck() || !loaded) && templatelist != null)
            {
                while(templatelist.templates.Contains(null))
                    templatelist.templates.Remove(null);
                options.Clear();
                foreach (UltTemplate template in templatelist.templates)
                {
                    options.Add(template.name);
                }

                selectedOption = Mathf.Clamp(selectedOption, 0, options.Count - 1);

                newReferences.Clear();
                if (templatelist.templates.Count > 0)
                {
                    while (newReferences.Count < templatelist.templates[selectedOption].references.Count)
                        newReferences.Add(null);
                }

                loaded = true;
            }
            if (templatelist != null && templatelist.templates.Count > 0)
            {


                EditorGUI.BeginChangeCheck();
                EditorGUILayout.BeginHorizontal();
                selectedOption = EditorGUILayout.Popup(
                    "Template",
                    selectedOption,
                    options.ToArray()
                );

                if (EditorGUI.EndChangeCheck())
                {
                    newReferences.Clear();
                    while (newReferences.Count < templatelist.templates[selectedOption].references.Count)
                        newReferences.Add(null);
                }

                if (GUILayout.Button("Remove", GUILayout.Width(60)))
                {
                    templatelist.templates.RemoveAt(selectedOption);
                    if (templatelist.templates.Count == 0)
                    {
                        options.Clear();
                        newReferences.Clear();
                        selectedOption = 0;
                        EditorGUILayout.EndHorizontal();
                        return;
                    }
                    selectedOption = 0;

                    options.Clear();
                    foreach (UltTemplate template in templatelist.templates)
                    {
                        options.Add(template.name);
                    }

                    selectedOption = Mathf.Clamp(selectedOption, 0, options.Count - 1);

                    newReferences.Clear();
                    if (templatelist.templates.Count > 0)
                    {
                        while (newReferences.Count < templatelist.templates[selectedOption].references.Count)
                            newReferences.Add(null);
                    }
                }
                EditorGUILayout.EndHorizontal();


                EditorGUILayout.Space(5);

                Rect rect = EditorGUILayout.GetControlRect(false, 1);
                EditorGUI.DrawRect(rect, Color.gray);

                EditorGUILayout.Space(5);


                scroll = EditorGUILayout.BeginScrollView(scroll);

                for (int i = 0; i<templatelist.templates[selectedOption].references.Count; i++)
                {
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                    Object obj = templatelist.templates[selectedOption].references[i];
                    newReferences[i] = EditorGUILayout.ObjectField(
                        obj.name,
                        newReferences[i],
                        obj.GetType(),
                        true
                    );

                    EditorGUILayout.EndVertical();

                }
                EditorGUILayout.EndScrollView();

                GUILayout.Space(5);
                if (GUILayout.Button("Confirm"))
                {
                    var u = new UltEvent();
                    u.CopyFrom(templatelist.templates[selectedOption].ultEvent);
                    for(int i = 0; i<newReferences.Count; i++)
                    {
                        UltTemplate.SwapReference(u, templatelist.templates[selectedOption].references[i], newReferences[i]);
                    }
                    UltMenuExtras.PasteAddEvents(ultEvent, u);
                }

            }

        }
    }
}
#endif