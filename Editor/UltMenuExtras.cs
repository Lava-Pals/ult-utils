#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UltEvents;
using UltEvents.Editor;
using UnityEditor;
using UnityEngine;
using Clipboard = UltEvents.Editor.Clipboard;

namespace LavaPals.Editor
{
    public static class UltMenuExtras
    {

        // Quick actions for easier access to common calls
        public static PersistentCall GetTypeofType => new(typeof(Reflectors).GetMethod("get_TypeOfType", UltEventUtils.AnyAccessBindings), null);
        public static PersistentCall ArrayCreateInstance => new(typeof(Array).GetMethod("CreateInstance", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Type), typeof(int) }, null), null);
        public static PersistentCall ArraySetElement => new(typeof(Accessors).GetMethod("SetArrayElement", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Array), typeof(int), typeof(object) }, null), null);
        private static PersistentCall CreateGetTypeCall(Type type)
        {
            var m = typeof(Reflectors).GetMethod("GetType", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(string) }, null);
            PersistentCall call = new(m, null);
            string name = $"{type.FullName}, {Path.GetFileName(type.Assembly.Location)}";
            call.SetArguments(name.EndsWith(".dll") ? name[..^4] : name);
            return call;
        }
        private static PersistentCall CreateGetMethod(Type type)
        {
            var m = typeof(Reflectors).GetMethod("GetMethod", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Type), typeof(string), typeof(Type[]) }, null);
            PersistentCall call = new(m, null);
            return call;
        }
        private static void CreateRefTypeCall(Type type, out PersistentCall call1, out PersistentCall call2)
        {
            var m = typeof(Reflectors).GetMethod("GetType", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(string), typeof(bool), typeof(bool) }, null);
            call1 = new(m, null);
            string name = $"{type.FullName}, {Path.GetFileName(type.Assembly.Location)}";
            call1.SetArguments(name.EndsWith(".dll") ? name[..^4] : name);
            m = typeof(Reflectors).GetMethod("MakeByRefType", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Type) }, null);
            call2 = new(m, null);
        }


        private static void ConfigureType(this PersistentArgument arg, Type type)
        {

            var argType = PersistentArgument.GetArgumentType(type, out string _, out int _);
            PropertyInfo property = typeof(PersistentArgument).GetProperty("Type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            property.SetValue(arg, argType);

            if (argType == PersistentArgumentType.Enum || argType == PersistentArgumentType.Object)
            {
                typeof(PersistentArgument).GetField("_String", UltEventUtils.AnyAccessBindings).SetValue(arg, $"{type.FullName}, {type.Assembly.FullName}");
            }

        }

        public static MethodInfo CreateMethodSetup(UltEventBase originalEvent, GameObject orgObj, MethodInfo info, out SystemObjectHolder methodHolder, out SystemObjectHolder argumentHolder, out BoolHolder stateHolder, bool remove = false)
        {
            // Setup
            const string undoName = "Generate UltEvent Method";
            GameObject obj = new GameObject($"MethodSetup for {info.Name}");
            Undo.RegisterCreatedObjectUndo(obj, undoName);
            Undo.SetTransformParent(obj.transform, orgObj.transform, undoName);
            UltEventHolder ultEventHolder = Undo.AddComponent<UltEventHolder>(obj);
            UltEvent e = ultEventHolder.Event;

            if (originalEvent.PersistentCallsList.Count > 0 && remove)
                originalEvent.PersistentCallsList.RemoveAt(originalEvent.PersistentCallsList.Count - 1);

            e.PersistentCallsList.Add(GetTypeofType); // get_TypeOfType for arrays

            int pad = 0;

            // Get parameter types
            foreach (ParameterInfo arg in info.GetParameters())
            {
                if (arg.ParameterType.IsByRef)
                {
                    CreateRefTypeCall(arg.ParameterType.GetElementType(), out PersistentCall call1, out PersistentCall call2);
                    e.PersistentCallsList.Add(call1);
                    call2.SetArguments(e.PersistentCallsList.Count - 1);
                    e.PersistentCallsList.Add(call2);
                    pad++;
                    continue;
                }

                var call = CreateGetTypeCall(arg.ParameterType);
                e.PersistentCallsList.Add(call);
            }

            // Create array for the parameter types
            var parameters = info.GetParameters();
            int length = parameters.Length;
            var c = ArrayCreateInstance;
            c.SetArguments(0, length);
            e.PersistentCallsList.Add(c);
            int tPad = 0;
            // Populate array
            for (int i = 0; i < length; i++)
            {
                c = ArraySetElement;
                if (parameters[i].ParameterType.IsByRef)
                {
                    c.SetArguments(length + 1 + pad, i, i + 2 + tPad);
                    tPad++;
                }
                else
                    c.SetArguments(length + 1 + pad, i, i + 1 + tPad);
                e.PersistentCallsList.Add(c);
            }

            e.PersistentCallsList.Add(CreateGetTypeCall(info.DeclaringType)); // Get type for the declaring type

            // Get the requested method
            c = CreateGetMethod(info.DeclaringType);
            c.SetArguments(length * 2 + 2 + pad, info.Name, length + 1 + pad);
            e.PersistentCallsList.Add(c);

            methodHolder = Undo.AddComponent<SystemObjectHolder>(obj); // Store the method info in a holder
            c = new PersistentCall();
            c.SetMethod(typeof(SystemObjectHolder).GetMethod("set_HeldValue", UltEventUtils.AnyAccessBindings), methodHolder);
            c.SetArguments(e.PersistentCallsList.Count - 1);
            e.PersistentCallsList.Add(c);


            // Create array for the arguments later used when invoking
            e.PersistentCallsList.Add(CreateGetTypeCall(typeof(object)));
            c = ArrayCreateInstance;
            c.SetArguments(e.PersistentCallsList.Count - 1, length);
            e.PersistentCallsList.Add(c);

            argumentHolder = Undo.AddComponent<SystemObjectHolder>(obj);            // Store the argument array in a holder
            c = new PersistentCall();
            c.SetMethod(typeof(SystemObjectHolder).GetMethod("set_HeldValue", UltEventUtils.AnyAccessBindings), argumentHolder);
            c.SetArguments(e.PersistentCallsList.Count - 1);
            e.PersistentCallsList.Add(c);

            stateHolder = Undo.AddComponent<BoolHolder>(obj);
            c = new PersistentCall();
            c.SetMethod(typeof(BoolHolder).GetMethod("set_HeldValue", UltEventUtils.AnyAccessBindings), stateHolder);
            c.SetArguments(true);
            e.PersistentCallsList.Add(c);


            return info;
        }
        public static void GenerateMethod(UltEventBase originalEvent, GameObject orgObj, UnityEngine.Object undoTarget, MethodInfo info, bool remove = false)
        {
            const string undoName = "Generate UltEvent Method";
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(undoName);

            UnityEngine.Object target = undoTarget != null ? undoTarget : orgObj;
            Undo.RegisterCompleteObjectUndo(target, undoName);

            try
            {
                var x = CreateMethodSetup(originalEvent, orgObj, info, out SystemObjectHolder holder, out SystemObjectHolder argumentHolder, out BoolHolder stateHolder, remove);

                AddInvoker(originalEvent, x, holder, argumentHolder, stateHolder.GetComponent<UltEventHolder>(), stateHolder);

                EditorUtility.SetDirty(target);

                if (PrefabUtility.IsPartOfPrefabInstance(target))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(target);

                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }
        public static void AddInvoker(UltEventBase e, MethodInfo info, SystemObjectHolder objectHolder, SystemObjectHolder argumentHolder, UltEventHolder setupEvent, BoolHolder stateHolder)
        {
            PersistentCall c;
            var parameters = info.GetParameters();
            int length = parameters.Length;
            int startIndex = e.PersistentCallsList.Count;

            // Invoke setup if needed.
            c = new PersistentCall();
            c.SetMethod(typeof(BoolHolder).GetMethod("get_HeldValue", UltEventUtils.AnyAccessBindings), stateHolder);
            e.PersistentCallsList.Add(c);

            c = new PersistentCall();
            c.SetMethod(typeof(Operators).GetMethod("Invert", UltEventUtils.AnyAccessBindings), null);
            c.PersistentArguments[0].LinkToReturnValue(e, startIndex);
            e.PersistentCallsList.Add(c);

            c = new PersistentCall();
            c.SetMethod(typeof(UltEventHolder).GetMethod("InvokeIf", UltEventUtils.AnyAccessBindings), setupEvent);
            c.PersistentArguments[0].LinkToReturnValue(e, startIndex + 1);
            e.PersistentCallsList.Add(c);

            // Get the target object
            c = new PersistentCall();
            c.SetMethod(typeof(SystemObjectHolder).GetMethod("get_HeldValue", UltEventUtils.AnyAccessBindings), objectHolder);
            e.PersistentCallsList.Add(c);

            // Get the argument array
            c = new PersistentCall();
            c.SetMethod(typeof(SystemObjectHolder).GetMethod("get_HeldValue", UltEventUtils.AnyAccessBindings), argumentHolder);
            e.PersistentCallsList.Add(c);



            // Populate the argument array
            for (int i = 0; i < length; i++)
            {
                if (parameters[i].ParameterType.IsByRef)
                    continue;
                c = ArraySetElement;
                c.SetArguments(startIndex + 4, i);
                c.PersistentArguments[2].ConfigureType(info.GetParameters()[i].ParameterType);
                e.PersistentCallsList.Add(c);
            }

            // Invoke the method
            c = new(typeof(Reflectors).GetMethod("Invoke", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(MethodInfo), typeof(object), typeof(object[]) }, null), null);
            c.SetArguments(startIndex+3, 0, startIndex + 4);
            c.PersistentArguments[1].ConfigureType(typeof(UnityEngine.Object));
            e.PersistentCallsList.Add(c);

        }


        public static void PasteAddEvents(UltEventBase event1, UltEventBase event2)
        {
            int count = event1.PersistentCallsList.Count;
            foreach (PersistentCall callx in event2.PersistentCallsList)
            {
                var call = new PersistentCall();
                call.CopyFrom(callx);
                event1.PersistentCallsList.Add(call);
                var x = event1.PersistentCallsList[^1];

                foreach (PersistentArgument argument in x.PersistentArguments)
                    if (argument.Type == PersistentArgumentType.ReturnValue)
                        argument.ReturnedValueIndex += count;
            }
        }

        public static void DoMethodGenerationUI(GenericMenu menu, SerializedProperty property)
        {
            menu.AddItem(new GUIContent("Ult Utils/Generate Method (Last Call)"), false, () =>
            {
                var events = property.GetValues<UltEventBase>();
                var target = property.serializedObject.targetObject as Component;
                if (target == null)
                    return;
                MethodInfo info = (MethodInfo)events[0].PersistentCallsList[^1].Method;
                if (info == null) return;

                GenerateMethod(events[0], target.gameObject, target, info, true);
                property.OnPropertyChanged();
            });
        }
        public static void DoMethodGenerationWizardUI(GenericMenu menu, SerializedProperty property)
        {
            menu.AddItem(new GUIContent("Ult Utils/Generate Method (Wizard)"), false, () =>
            {
                var events = property.GetValues<UltEventBase>();
                var target = property.serializedObject.targetObject as Component;
                if (target == null)
                    return;
                MethodGenerationWizard.ShowWizard(events[0], target.gameObject, target);
            });
        }

        public static void DoPasteAddUI(GenericMenu menu, SerializedProperty property)
        {
            menu.AddItem(new GUIContent("Ult Utils/Paste (Add)"), false, () =>
            {
                var events = property.GetValues<UltEventBase>();
                var target = property.serializedObject.targetObject as Component;
                if (target == null)
                    return;
                if (Clipboard.HasEvent)
                {
                    FieldInfo field = typeof(Clipboard).GetField("_Event", BindingFlags.NonPublic | BindingFlags.Static);
                    PasteAddEvents(events[0], (UltEventBase)field.GetValue(null));
                }
            });
        }
        public static void DoTemplateUI(GenericMenu menu, SerializedProperty property)
        {
            menu.AddItem(new GUIContent("Ult Utils/Templates/Save As Template"), false, () =>
            {
                var events = property.GetValues<UltEventBase>();
                var target = property.serializedObject.targetObject as Component;
                if (target == null)
                    return;
                TemplateCreator.ShowWizard(events[0]);
            });
            menu.AddItem(new GUIContent("Ult Utils/Templates/Add Template"), false, () =>
            {
                var events = property.GetValues<UltEventBase>();
                var target = property.serializedObject.targetObject as Component;
                if (target == null)
                    return;
                TemplateAssigner.ShowWizard(events[0]);
            });
        }


        [InitializeOnLoadMethod]
        private static void OnPropertyContextMenu()
        {
            EditorApplication.contextualPropertyMenu += (menu, property) =>
            {
                if (property.propertyType != SerializedPropertyType.Generic)
                    return;

                var accessor = property.GetAccessor();
                if (accessor == null)
                    return;

                var type = accessor.GetFieldElementType(property);
                if (typeof(UltEventBase).IsAssignableFrom(type))
                {
                    DoMethodGenerationUI(menu, property);
                    DoMethodGenerationWizardUI(menu, property);
                    DoPasteAddUI(menu, property);
                    DoTemplateUI(menu, property);
                }

            };
        }
    }
}
#endif