#if UNITY_EDITOR
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

// XR-versionen av Cowboy Bankai. Bygger en ny scen (Prototype4_XR) från desktop-scenen,
// så att desktop/webb-versionen lämnas orörd.
public static class CowboyXRSetup
{
    const string SrcScene = "Assets/Samples/ExtralityLab@DSV/0.2.2/CwC-Starting-Assets/Unit 4/Scenes/Prototype 4.unity";
    const string Folder = "Assets/Unit4/Scenes";
    const string DstScene = Folder + "/Prototype4_XR.unity";
    const string Gen = "Assets/Unit4/Generated";

    static string FindAsset(string filter, string fileName)
    {
        foreach (var guid in AssetDatabase.FindAssets(filter))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileName(path) == fileName) return path;
        }
        Debug.LogError("Cowboy XR: hittar inte " + fileName);
        return null;
    }

    [MenuItem("Tools/Unit 4 Slash/8 Bygg XR-versionen")]
    public static void BuildXRScene()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Unit4", "Scenes");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DstScene) != null) AssetDatabase.DeleteAsset(DstScene);
        AssetDatabase.CopyAsset(SrcScene, DstScene);
        var scene = EditorSceneManager.OpenScene(DstScene, OpenSceneMode.Single);

        float top = GameObject.Find("Island").GetComponent<Renderer>().bounds.max.y;

        // 1. Desktopkameran och desktop-spelaren behövs inte: i XR är spelaren du själv
        var focal = GameObject.Find("Focal Point");
        if (focal != null) Object.DestroyImmediate(focal);
        var player = GameObject.Find("Player");
        if (player != null) player.SetActive(false);

        // 2. XR Origin med locomotion (joystick-förflyttning och vridning) från Starter Assets
        var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FindAsset("XR Origin (XR Rig) t:Prefab", "XR Origin (XR Rig).prefab"));
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene);
        rig.transform.SetPositionAndRotation(new Vector3(0, top, -5f), Quaternion.identity);
        var origin = rig.GetComponent<XROrigin>();
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        PrefabUtility.RecordPrefabInstancePropertyModifications(origin);
        if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

        // 3. Osynlig kropp som tar emot bollträffar
        var bodyGo = new GameObject("XR Player Body");
        bodyGo.transform.position = new Vector3(0, top + 0.9f, -5f);
        var capsule = bodyGo.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.height = 1.6f;
        capsule.radius = 0.35f;
        var bodyRb = bodyGo.AddComponent<Rigidbody>();
        bodyRb.isKinematic = true;
        bodyRb.useGravity = false;
        bodyGo.AddComponent<XRPlayerBody>();

        // 4. Svärdet: ett XR Grab Interactable som svävar framför spelaren
        BuildSword(new Vector3(0.35f, top + 1.1f, -4.3f));

        // 5. 3D-GUI: skylten flyttas ut i världen och får en Restart-knapp
        BuildWorldUI(top, rig.GetComponentInChildren<Camera>());

        // 6. Scenen måste finnas i Build Settings för att Restart (LoadScene) ska fungera
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == DstScene))
        {
            scenes.Add(new EditorBuildSettingsScene(DstScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cowboy XR: XR-scenen klar (" + DstScene + ").");
    }

    static GameObject Part(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void BuildSword(Vector3 pos)
    {
        var steel = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Sword_Steel.mat");
        var wood = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Sword_Handle.mat");
        var trailMat = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Sword_Trail.mat");

        var root = new GameObject("XR Sword");
        root.transform.SetPositionAndRotation(pos, Quaternion.Euler(-20f, 0, 0));

        // Handtaget har en vanlig collider (det man greppar), klingan en trigger (det som slår)
        Part("Handle", root.transform, Vector3.zero, new Vector3(0.045f, 0.045f, 0.22f), wood, true);
        Part("Guard", root.transform, new Vector3(0, 0, 0.13f), new Vector3(0.22f, 0.03f, 0.045f), wood, false);
        var blade = Part("Blade", root.transform, new Vector3(0, 0, 0.62f), new Vector3(0.06f, 0.012f, 0.95f), steel, true);
        var bladeCol = blade.GetComponent<BoxCollider>();
        bladeCol.isTrigger = true;
        bladeCol.size = new Vector3(3f, 6f, 1f);   // lite tjockare träffzon än själva klingan

        var tip = new GameObject("Tip");
        tip.transform.SetParent(root.transform, false);
        tip.transform.localPosition = new Vector3(0, 0, 1.08f);
        var trail = tip.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMat;
        trail.time = 0.25f;
        trail.widthMultiplier = 0.08f;
        trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.8f, 0.3f), 1) },
                  new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) });
        trail.colorGradient = g;

        var grip = new GameObject("Grip Attach");
        grip.transform.SetParent(root.transform, false);
        grip.transform.localPosition = new Vector3(0, 0, -0.02f);

        // Kinematisk: svärdet svävar kvar där man släpper det i stället för att ramla
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        var grab = root.AddComponent<XRGrabInteractable>();
        grab.attachTransform = grip.transform;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;

        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;

        var sword = root.AddComponent<XRSword>();
        sword.grab = grab;
        sword.bladeRenderer = blade.GetComponent<Renderer>();
        sword.trail = trail;
        sword.audioSource = audio;
        sword.grabSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/OwnSound/WOW.wav");
        sword.hitSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Gen + "/Swoosh.wav");

        blade.AddComponent<XRSwordBlade>().sword = sword;
    }

    static void BuildWorldUI(float top, Camera xrCamera)
    {
        var canvasGo = GameObject.Find("Slash Canvas");
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera;   // Event Camera = XR-kameran
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1600, 900);
        rt.position = new Vector3(0, top + 2.3f, 1.5f);
        rt.rotation = Quaternion.identity;
        rt.localScale = Vector3.one * 0.004f;
        // Större text, så att den går att läsa på håll i VR
        foreach (var t in canvasGo.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            bool gameOver = t.name.Contains("Game Over");
            t.fontSize = gameOver ? 150 : 110;
            t.rectTransform.sizeDelta = gameOver ? new Vector2(1500, 600) : new Vector2(700, 160);
        }
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler != null) Object.DestroyImmediate(scaler);
        if (canvasGo.GetComponent<TrackedDeviceGraphicRaycaster>() == null)
            canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();

        // Halvgenomskinlig bakgrund så att texten syns mot himlen
        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        bg.transform.SetAsFirstSibling();
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.1f, 0.05f, 0.08f, 0.6f);
        bg.GetComponent<Image>().raycastTarget = false;   // bara knappen ska fånga strålen

        // Restart-knapp som trycks med kontrollerns stråle
        var btnGo = new GameObject("Restart Button", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(canvasGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0, 110);
        btnRt.sizeDelta = new Vector2(620, 240);
        btnGo.GetComponent<Image>().color = new Color(0.8f, 0.15f, 0.1f);
        var button = btnGo.GetComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.85f, 0.4f);   // affordance: knappen lyser när man pekar på den
        colors.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        button.colors = colors;
        var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(btnGo.transform, false);
        label.text = "RESTART";
        label.fontSize = 90;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        var lRt = label.rectTransform;
        lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
        lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;

        var gm = Object.FindAnyObjectByType<SlashGameManager>();
        gm.freezeOnGameOver = false;                       // i VR får spelet inte frysa
        gm.restartHint = "Press RESTART to play again";
        EditorUtility.SetDirty(gm);
        UnityEventTools.AddPersistentListener(button.onClick, gm.RestartGame);

        // UI-input från XR-kontrollerna i stället för mus/tangentbord
        var es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null) es = new GameObject("XR UI Event System").AddComponent<EventSystem>();
        foreach (var module in es.GetComponents<BaseInputModule>())
            if (!(module is XRUIInputModule)) Object.DestroyImmediate(module);
        var uiModule = es.GetComponent<XRUIInputModule>();
        if (uiModule == null) uiModule = es.gameObject.AddComponent<XRUIInputModule>();
        // XRI:s standardinställningar för UI-input (samma preset som i labbinstruktionerna)
        var preset = AssetDatabase.LoadAssetAtPath<UnityEditor.Presets.Preset>(
            FindAsset("XRI Default XR UI Input Module t:Preset", "XRI Default XR UI Input Module.preset"));
        if (preset != null) preset.ApplyTo(uiModule);
        es.transform.SetAsFirstSibling();   // Event System måste vara aktivt innan kontrollernas interactors startar
    }

    // APK för Quest med bara XR-scenen (ändrar inte Build Settings-listan)
    [MenuItem("Tools/Unit 4 Slash/9 Bygg XR-APK (Quest)")]
    public static void BuildXRApk()
    {
        PlayerSettings.productName = "CowboyBankaiXR";   // eget namn så att den inte skriver över labbens app
        var options = new BuildPlayerOptions
        {
            scenes = new[] { DstScene },
            locationPathName = "Builds/XR/CowboyBankaiXR.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = UnityEditor.BuildPipeline.BuildPlayer(options);
        Debug.Log("Cowboy XR: APK-bygget blev " + report.summary.result + " (" + options.locationPathName + ")");
    }
}
#endif
