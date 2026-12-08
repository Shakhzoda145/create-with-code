using System;
using System.Collections;
using System.Text;
using NativeWebSocket;
using UnityEngine;

// Tangible-tillägg: kopplar Cowboy Bankai till ESP32 via WebSocket-servern (Python).
// Meddelanden följer labbens format TYPE:VALUE.
//   ESP32 -> Unity:  "button:1" = knappen trycks ner  -> karaktären hugger med svärdet
//   Unity -> ESP32:  "LED_INTENSITY:255/0"            -> lysdioden blinkar när ett liv förloras
//                                                        och lyser fast vid game over
public class CowboyTangibleClient : MonoBehaviour
{
    public string serverIP = "XXX.XXX.XXX.XXX";   // IP:n som Python-servern skriver ut
    public int serverPort = 8081;
    public SumoPlayerController player;          // karaktären som ska hugga

    public int blinkCount = 3;                   // antal blinkningar när ett liv förloras
    public float blinkTime = 0.15f;              // sekunder per blink (av/på)

    private WebSocket websocket;
    private Coroutine ledRoutine;

    async void Start()
    {
        if (player == null) player = FindFirstObjectByType<SumoPlayerController>();
        SlashGameManager.OnPlayerHit += HandlePlayerHit;

        websocket = new WebSocket("ws://" + serverIP + ":" + serverPort);

        websocket.OnOpen += () =>
        {
            Debug.Log("[ESP32] Ansluten till WebSocket-servern");
            Send("Device (Unity): Cowboy Bankai");
            Send("LED_INTENSITY:0");   // börja med släckt lysdiod
        };

        websocket.OnMessage += (bytes) =>
        {
            string message = Encoding.UTF8.GetString(bytes);
            Debug.Log("[ESP32] Mottaget: " + message);
            IncomingMessageParser(message);
        };

        websocket.OnError += (error) => Debug.LogWarning("[ESP32] WebSocket-fel: " + error);
        websocket.OnClose += (code) => Debug.Log("[ESP32] Anslutningen stängdes");

        await websocket.Connect();
    }

    void Update()
    {
        #if !UNITY_WEBGL || UNITY_EDITOR
            if (websocket != null) websocket.DispatchMessageQueue();
        #endif
    }

    // Läser meddelanden i formatet TYPE:VALUE
    public void IncomingMessageParser(string msg)
    {
        int sep = msg.IndexOf(':');
        if (sep == -1) return;

        string type = msg.Substring(0, sep).Trim();
        string value = msg.Substring(sep + 1).Trim();

        if (type.Equals("button", StringComparison.OrdinalIgnoreCase) && value == "1")
        {
            Debug.Log("[ESP32] Knapp nedtryckt -> svärdshugg");
            if (player != null) player.Slash();
        }
    }

    // Anropas av SlashGameManager när spelaren förlorar ett liv
    void HandlePlayerHit(int livesLeft)
    {
        if (ledRoutine != null) StopCoroutine(ledRoutine);

        if (livesLeft <= 0)
        {
            Send("LED_INTENSITY:255");                   // game over: lyser fast
        }
        else
        {
            ledRoutine = StartCoroutine(BlinkRoutine());  // förlorat liv: blinkar
        }
    }

    IEnumerator BlinkRoutine()
    {
        for (int i = 0; i < blinkCount; i++)
        {
            Send("LED_INTENSITY:255");
            yield return new WaitForSecondsRealtime(blinkTime);
            Send("LED_INTENSITY:0");
            yield return new WaitForSecondsRealtime(blinkTime);
        }
        ledRoutine = null;
    }

    async void Send(string text)
    {
        if (websocket != null && websocket.State == WebSocketState.Open)
        {
            await websocket.SendText(text);
            Debug.Log("[ESP32] Skickat: " + text);
        }
        else
        {
            Debug.LogWarning("[ESP32] Inte ansluten, kunde inte skicka: " + text);
        }
    }

    async void OnDestroy()
    {
        SlashGameManager.OnPlayerHit -= HandlePlayerHit;
        if (websocket != null && websocket.State == WebSocketState.Open)
        {
            await websocket.SendText("LED_INTENSITY:0");
            await websocket.Close();
        }
    }
}
