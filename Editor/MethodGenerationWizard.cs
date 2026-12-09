#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UltEvents;
using UnityEditor;
using UnityEngine;


namespace LavaPals.Editor {
    public class MethodGenerationWizard : EditorWindow
    {
        private string typeName = "";
        private Type chosenType;

        private Vector2 scroll;

        MethodInfo[] methods;

        private int selectedIndex = -1;
        private List<string> methodNames = new List<string>();
        private string filter = "";

        private UltEventBase ultEvent;
        private GameObject targetObject;

        private UnityEngine.Object undoTarget;

        public static void ShowWizard(UltEventBase ultEvent, GameObject targetObject, UnityEngine.Object undoTarget = null)
        {
            var window = CreateInstance<MethodGenerationWizard>();

            window.titleContent = new GUIContent("Method Generation Wizard");
            window.position = new Rect(Screen.width / 2f, Screen.height / 2f, 600, 240);

            window.targetObject = targetObject;
            window.ultEvent = ultEvent;
            window.undoTarget = undoTarget;

            window.ShowUtility();
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField("Type", EditorStyles.boldLabel);

            typeName = EditorGUILayout.TextField(typeName);

            GUILayout.Space(10);
            if (EditorGUI.EndChangeCheck())
            {
                methodNames.Clear();
                selectedIndex = -1;
                methods = null;
                chosenType = Type.GetType(typeName, false, true);

                if (chosenType != null)
                {
                    methods = chosenType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static);
                    for (int i = 0; i < methods.Length; i++)
                    {

                        string name = $"{(methods[i].GetReturnType().Name)} {methods[i].Name} (";
                        var parameters = methods[i].GetParameters();
                        foreach (var param in parameters)
                        {
                            name += $"{(param.IsOut ? "out " : "")}{param.ParameterType.Name} {param.Name}, ";
                        }
                        if (parameters.Length > 0)
                            name = name.Substring(0, name.Length - 2);
                        name += ")";
                        if (methods[i].IsStatic)
                            name += " (Static)";

                        methodNames.Add(name);
                    }


                }

            }
            if (chosenType == null)
            {
                EditorGUILayout.HelpBox("Type not found.", MessageType.Error);
            }
            else
            {
                EditorGUILayout.HelpBox($"Type found: {chosenType.FullName}", MessageType.None);
            }


            if (chosenType != null && methods != null)
            {
                EditorGUILayout.LabelField("Filter", EditorStyles.boldLabel);

                filter = EditorGUILayout.TextField(filter);

                scroll = EditorGUILayout.BeginScrollView(scroll);

                for (int i = 0; i < methodNames.Count; i++)
                {
                    string item = methodNames[i];

                    if (!string.IsNullOrEmpty(filter) &&
                        !item.Contains(filter, StringComparison.OrdinalIgnoreCase))
                        continue;

                    bool selected = selectedIndex == i;

                    bool newSelected = EditorGUILayout.ToggleLeft(
                        item,
                        selected
                    );

                    if (newSelected)
                        selectedIndex = i;
                }


                EditorGUILayout.EndScrollView();

                GUILayout.Space(10);



                if (selectedIndex >= 0)
                {
                    if (GUILayout.Button("Confirm"))
                    {
                        MethodInfo selectedMethod = methods[selectedIndex];
                        UltMenuExtras.GenerateMethod(ultEvent, targetObject, undoTarget, selectedMethod);
                    }


                    EditorGUILayout.LabelField($"Selected: ({selectedIndex}) {methodNames[selectedIndex]}");
                }
            }
        }
    }
}
#endif