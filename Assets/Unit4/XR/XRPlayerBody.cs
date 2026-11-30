using UnityEngine;

// XR-tillägg: en osynlig kropp som följer huvudet (XR-kameran).
// Rullar en boll in i kroppen förlorar spelaren ett liv, precis som i desktopversionen.
public class XRPlayerBody : MonoBehaviour
{
    public Transform head;
    private Rigidbody body;

    void Start()
    {
        body = GetComponent<Rigidbody>();
        if (head == null && Camera.main != null) head = Camera.main.transform;
    }

    void FixedUpdate()
    {
        if (head == null) return;
        Vector3 p = head.position;
        body.MovePosition(new Vector3(p.x, p.y - 0.8f, p.z));   // mitt på överkroppen
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy")) return;
        if (SlashGameManager.instance != null) SlashGameManager.instance.PlayerHit();
        Destroy(other.gameObject);
    }
}
