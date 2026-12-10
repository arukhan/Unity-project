using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

[InitializeOnLoad]
public static class AudioMixerSetup
{
    const string MixerPath = "Assets/Resources/Audio/MainMixer.mixer";

    static AudioMixerSetup()
    {
        if (!File.Exists(MixerPath))
            EditorApplication.delayCall += CreateIfMissing;
    }

    static void CreateIfMissing()
    {
        if (File.Exists(MixerPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += CreateIfMissing;
            return;
        }
        CreateMainMixer();
    }

    [MenuItem("Dead Drop/Audio/Create MainMixer")]
    public static void CreateMainMixer()
    {
        if (File.Exists(MixerPath))
        {
            Debug.Log("MainMixer already exists at " + MixerPath);
            return;
        }

        string dir = Path.GetDirectoryName(MixerPath);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        Assembly editorAsm = typeof(Editor).Assembly;
        Type controllerType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
        Type groupType = editorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
        Type exposedType = editorAsm.GetType("UnityEditor.Audio.ExposedAudioParameter");

        if (controllerType == null || groupType == null || exposedType == null)
        {
            Debug.LogError("Could not resolve UnityEditor.Audio mixer controller types.");
            return;
        }

        const BindingFlags AnyFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        MethodInfo createMixer = FindMethod(controllerType, "CreateMixerControllerAtPath", AnyFlags);
        object mixer = createMixer?.Invoke(null, new object[] { MixerPath });
        if (mixer == null)
        {
            Debug.LogError("Failed to create AudioMixerController at " + MixerPath);
            return;
        }

        PropertyInfo masterProp = controllerType.GetProperty("masterGroup", AnyFlags);
        object masterGroup = masterProp?.GetValue(mixer);
        if (masterGroup == null)
        {
            Debug.LogError("MainMixer created but masterGroup was null.");
            return;
        }

        object musicGroup = CreateChildGroup(controllerType, mixer, masterGroup, "Music", AnyFlags);
        object sfxGroup = CreateChildGroup(controllerType, mixer, masterGroup, "SFX", AnyFlags);
        object uiGroup = CreateChildGroup(controllerType, mixer, masterGroup, "UI", AnyFlags);

        MethodInfo getVolGuid = FindMethod(groupType, "GetGUIDForVolume", AnyFlags);
        PropertyInfo exposedProp = controllerType.GetProperty("exposedParameters", AnyFlags);
        FieldInfo guidField = FindFieldByType(exposedType, "GUID") ?? exposedType.GetField("guid", AnyFlags);
        FieldInfo nameField = exposedType.GetField("name", AnyFlags) ?? FindFieldByType(exposedType, "String");

        var entries = new[]
        {
            (masterGroup, "MasterVolume"),
            (musicGroup, "MusicVolume"),
            (sfxGroup, "SFXVolume"),
            (uiGroup, "UIVolume")
        };

        Array exposedArray = Array.CreateInstance(exposedType, entries.Length);
        for (int i = 0; i < entries.Length; i++)
        {
            object guid = getVolGuid.Invoke(entries[i].Item1, null);
            object param = Activator.CreateInstance(exposedType);
            guidField.SetValue(param, guid);
            nameField.SetValue(param, entries[i].Item2);
            exposedArray.SetValue(param, i);
        }

        exposedProp.SetValue(mixer, exposedArray);

        EditorUtility.SetDirty((UnityEngine.Object)mixer);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var loaded = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        Debug.Log("Created AudioMixer at " + MixerPath + " (loaded=" + (loaded != null) + ")");
    }

    static object CreateChildGroup(Type controllerType, object mixer, object parentGroup, string groupName, BindingFlags flags)
    {
        MethodInfo createGroup = FindMethod(controllerType, "CreateNewGroup", flags);
        ParameterInfo[] createParams = createGroup.GetParameters();
        object[] args = createParams.Length == 2
            ? new object[] { groupName, false }
            : new object[] { groupName };
        object group = createGroup.Invoke(mixer, args);

        MethodInfo addChild = FindMethod(controllerType, "AddChildToParent", flags);
        ParameterInfo[] addParams = addChild.GetParameters();
        if (addParams.Length == 3)
            addChild.Invoke(mixer, new object[] { group, parentGroup, false });
        else
            addChild.Invoke(mixer, new object[] { group, parentGroup });

        return group;
    }

    static MethodInfo FindMethod(Type targetType, string methodName, BindingFlags flags)
    {
        foreach (MethodInfo m in targetType.GetMethods(flags))
            if (m.Name == methodName)
                return m;
        return null;
    }

    static FieldInfo FindFieldByType(Type targetType, string typeName)
    {
        foreach (FieldInfo f in targetType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            if (f.FieldType.Name == typeName)
                return f;
        return null;
    }
}
