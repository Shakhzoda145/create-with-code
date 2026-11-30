#if UNITY_EDITOR
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.OpenXR;

// Hjälpmenyer för XR-labben (XR-Introduction). Varje menyval motsvarar en del av instruktionerna.
public static class XRLabSetup
{
    const string XriActions = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/XRI Default Input Actions.inputactions";
    const string RigPrefab = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string ScenePath = "Assets/Samples/ExtralityLab@DSV/0.2.2/XR-Introduction/Lab-Exercises/Scenes/Level01-XR.unity";

    // Projektinställningar: project-wide actions, OpenXR, Meta Quest Support, Player, simulatorn
    [MenuItem("Tools/XR Lab/1 Projektinställningar")]
    public static void ConfigureProject()
    {
        // 1. XRI Default Input Actions blir projektets project-wide actions
        var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(XriActions);
        EditorBuildSettings.AddConfigObject("com.unity.input.settings.actions", asset, true);
        InputSystem.actions = asset;

        // 2. OpenXR: kontrollprofiler för Quest 2 och Quest 3/3s, Meta Quest Support för Android
        foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (settings == null) continue;
            foreach (var f in settings.GetFeatures())
            {
                string n = f.GetType().Name;
                if (n == "OculusTouchControllerProfile" || n == "MetaQuestTouchProControllerProfile" ||
                    (group == BuildTargetGroup.Android && n == "MetaQuestFeature"))
                {
                    f.enabled = true;
                    EditorUtility.SetDirty(f);
                }
            }
        }

        // 3. Player: unikt namn och appen döps efter Product Name
        PlayerSettings.companyName = "DSVStudent";
        PlayerSettings.productName = "MarbleXR";
        var ps = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
        var so = new SerializedObject(ps);
        var prop = so.FindProperty("overrideDefaultApplicationIdentifier");
        if (prop != null) { prop.boolValue = false; so.ApplyModifiedProperties(); }
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // 4. Importera samplen XR Interaction Simulator
        foreach (var sample in UnityEditor.PackageManager.UI.Sample.FindByPackage("com.unity.xr.interaction.toolkit", null))
        {
            if (sample.displayName.Contains("Simulator") && !sample.isImported)
                sample.Import(UnityEditor.PackageManager.UI.Sample.ImportOptions.HideImportWindow);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("XR Lab: projektinställningar klara.");
    }

    [MenuItem("Tools/XR Lab/2 Byt till Android")]
    public static void SwitchToAndroid()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
    }

    // Task 1: byt 2D-kameran mot en XR Origin och koppla om input-referenserna
    [MenuItem("Tools/XR Lab/3 Bygg XR-scenen")]
    public static void SetupScene()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Spelaren ska stå där skrivbordskameran stod, men på golvet (y = 0)
        Vector3 pos = Vector3.zero;
        float yaw = 0;
        var cam = GameObject.Find("VirtualCamera") ?? GameObject.Find("Main Camera");
        if (cam != null) { pos = cam.transform.position; yaw = cam.transform.eulerAngles.y; }
        Debug.Log("XR Lab: kamerans position var " + pos + ", vinkel " + yaw);

        foreach (var name in new[] { "Main Camera", "TargetGroup", "VirtualCamera", "XR Origin", "XR Origin (VR)", "XR Origin (XR Rig)" })
        {
            var go = GameObject.Find(name);
            while (go != null) { Object.DestroyImmediate(go); go = GameObject.Find(name); }
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab);
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        rig.transform.SetPositionAndRotation(new Vector3(pos.x, 0, pos.z), Quaternion.Euler(0, yaw, 0));
        var origin = rig.GetComponent<XROrigin>();
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        PrefabUtility.RecordPrefabInstancePropertyModifications(origin);

        if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

        // Koppla FlipperXR och TimingXR till de nya actions i XRI-filen (gruppen Puzzle)
        var refs = AssetDatabase.LoadAllAssetsAtPath(XriActions).OfType<InputActionReference>().ToList();
        var interact = refs.FirstOrDefault(r => r.name == "Puzzle/Interact");
        var restart = refs.FirstOrDefault(r => r.name == "Puzzle/Restart");
        foreach (var piece in Object.FindObjectsByType<BaseInteractivePuzzlePieceXR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            piece.interactActionReference = interact;
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece);
        }
        foreach (var timing in Object.FindObjectsByType<TimingRecordingXR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            timing.restartActionReference = restart;
            PrefabUtility.RecordPrefabInstancePropertyModifications(timing);
        }
        Debug.Log("XR Lab: Interact = " + (interact ? interact.name : "SAKNAS") + ", Restart = " + (restart ? restart.name : "SAKNAS"));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("XR Lab: XR-scenen klar.");
    }

    // Task 3: bygg en APK med bara XR-scenen (ändrar inte Build Settings-listan)
    [MenuItem("Tools/XR Lab/4 Bygg APK")]
    public static void BuildApk()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/XR/MarbleXR.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("XR Lab: bygget blev " + report.summary.result + ", storlek " + report.summary.totalSize / (1024 * 1024) + " MB");
    }
}
#endif
