using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Slash-tillägg: håller koll på poäng, liv och runda, och visar game over
public class SlashGameManager : MonoBehaviour
{
    public static SlashGameManager instance;   // så att andra skript lätt hittar den
    public static event System.Action<int> OnPlayerHit;   // Tangible-tillägg: skickar liv kvar (t.ex. till ESP32)

    public int lives = 3;
    public int score = 0;
    public int round = 1;
    public int killsPerRound = 4;              // så många bollar för att nå nästa runda
    public bool isGameActive = true;
    public bool freezeOnGameOver = true;       // XR-versionen fryser inte (då stannar även kontrollerna)
    public string restartHint = "Press R to play again";

    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI livesText;
    public TextMeshProUGUI roundText;
    public TextMeshProUGUI gameOverText;
    public AudioSource music;                 // bakgrundsmusiken
    public AudioClip hitSound;                // ljudet när man förlorar ett liv
    private AudioSource sfx;

    private float invulnerableUntil = 0;      // kort skydd efter en träff

    void Awake()
    {
        instance = this;
        Time.timeScale = 1;
    }

    void Start()
    {
        sfx = GetComponent<AudioSource>();
        gameOverText.gameObject.SetActive(false);
        UpdateUI();
    }

    void Update()
    {
        // R startar om när spelet är slut
        if (!isGameActive && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void AddKill()
    {
        if (!isGameActive) return;
        score++;
        if (score % killsPerRound == 0)
        {
            round++;
        }
        UpdateUI();
    }

    public void PlayerHit()
    {
        if (!isGameActive || Time.time < invulnerableUntil) return;
        lives--;
        if (sfx != null && hitSound != null) sfx.PlayOneShot(hitSound);
        invulnerableUntil = Time.time + 1.0f;
        if (lives <= 0)
        {
            GameOver();
        }
        UpdateUI();
        OnPlayerHit?.Invoke(lives);
    }

    void GameOver()
    {
        isGameActive = false;
        gameOverText.text = "GAME OVER\nPoints: " + score + "\n" + restartHint;
        gameOverText.gameObject.SetActive(true);
        if (freezeOnGameOver) Time.timeScale = 0;   // frys spelet (bara desktop)
        if (music != null) music.volume *= 0.3f; // sänk musiken vid game over
    }

    // XR-tillägg: anropas av Restart-knappen på 3D-skylten
    public void RestartGame()
    {
        Debug.Log("Restart-knappen trycktes");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void UpdateUI()
    {
        scoreText.text = "Points: " + score;
        livesText.text = "Lives: " + Mathf.Max(lives, 0);
        roundText.text = "Round " + round;
    }
}
