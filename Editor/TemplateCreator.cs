#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LavaPals.UltUtils;
using UltEvents;
using UnityEditor;
using UnityEngine;


namespace LavaPals.Editor {
    public class TemplateCreator : EditorWindow
    {
        private UltEventBase ultEvent;
        private string templateName;
        private bool saveConfiguration;

        public UltTemplateList templateList;
        public static void ShowWizard(UltEventBase ultEvent)
        {
            var window = CreateInstance<TemplateCreator>();



            window.titleContent = new GUIContent("Template Creator");
            window.position = new Rect(
                Screen.width / 2f,
                Screen.height / 2f,
                400,
                100
            );

            window.ultEvent = ultEvent;

            window.ShowUtility();
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField("Template name", EditorStyles.boldLabel);
            templateName = EditorGUILayout.TextField(templateName);
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField("Save configuration", EditorStyles.boldLabel);
            saveConfiguration = EditorGUILayout.Toggle(saveConfiguration);
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Save"))
            {
                if (string.IsNullOrEmpty(templateName))
                {
                    Debug.LogError("Template must contain a name!");
                    return;
                }
                GameObject go = new GameObject($"{templateName} (UltTemplate)");
                var template = go.AddComponent<UltTemplate>();
                template.CreateFromEvent(ultEvent, saveConfiguration);
                if(template.Save(out UltTemplate newTemplate) && templateList != null)
                {
                    templateList.templates.Add(newTemplate);
                }

            }

        }
    }
}
#endif