#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tangible-tillägg: lägger in ESP32-klienten i Prototype 4-scenen
public static class CowboyTangibleSetup
{
    const string ScenePath = "Assets/Samples/ExtralityLab@DSV/0.2.2/CwC-Starting-Assets/Unit 4/Scenes/Prototype 4.unity";

    [MenuItem("Tools/Unit 4 Slash/10 Lägg till ESP32-styrning (WebSocket)")]
    public static void AddTangibleClient()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject go = GameObject.Find("ESP32 Tangible Client");
        if (go == null) go = new GameObject("ESP32 Tangible Client");

        var client = go.GetComponent<CowboyTangibleClient>();
        if (client == null) client = go.AddComponent<CowboyTangibleClient>();
        client.player = Object.FindFirstObjectByType<SumoPlayerController>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = go;
        Debug.Log("ESP32 Tangible Client tillagd. Fyll i Server IP i Inspector.");
    }
}
#endif
