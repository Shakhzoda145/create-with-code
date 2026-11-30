using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// XR-tillägg: svärdet man greppar med kontrollern.
// Affordance: klingan blir ljusblå när man pekar på svärdet, guld när man håller det,
// en ljusstrimma följer spetsen och ett ljud spelas när man greppar och när man träffar.
public class XRSword : MonoBehaviour
{
    public XRGrabInteractable grab;
    public Renderer bladeRenderer;
    public TrailRenderer trail;
    public AudioSource audioSource;
    public AudioClip grabSound;
    public AudioClip hitSound;

    public Color idleColor = new Color(0.85f, 0.88f, 0.92f);
    public Color hoverColor = new Color(0.35f, 0.8f, 1f);
    public Color heldColor = new Color(1f, 0.78f, 0.2f);

    private MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        grab.hoverEntered.AddListener(_ => { Debug.Log("Pekar på svärdet"); Refresh(); });
        grab.hoverExited.AddListener(_ => Refresh());
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
        if (trail != null) trail.emitting = false;
        Refresh();
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        Debug.Log("Svärdet greppat");
        if (trail != null) { trail.Clear(); trail.emitting = true; }
        Play(grabSound);
        Refresh();
    }

    void OnRelease(SelectExitEventArgs args)
    {
        if (trail != null) trail.emitting = false;
        Refresh();
    }

    // Väljer färg efter läge: håller > pekar på > vilar
    void Refresh()
    {
        Color c = grab.isSelected ? heldColor : (grab.isHovered ? hoverColor : idleColor);
        bladeRenderer.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        bladeRenderer.SetPropertyBlock(block);
    }

    // Anropas av klingan (XRSwordBlade) när den nuddar något
    public void BladeHit(Collider other)
    {
        if (!grab.isSelected) return;          // bara när man håller svärdet
        if (!other.CompareTag("Enemy")) return;
        Debug.Log("Svärdet träffade en boll");
        Destroy(other.gameObject);
        if (SlashGameManager.instance != null) SlashGameManager.instance.AddKill();
        Play(hitSound);
    }

    void Play(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }
}
