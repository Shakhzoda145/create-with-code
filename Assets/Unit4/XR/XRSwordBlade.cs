using UnityEngine;

// XR-tillägg: sitter på klingans trigger-collider och skickar träffar vidare till svärdet
public class XRSwordBlade : MonoBehaviour
{
    public XRSword sword;

    void OnTriggerEnter(Collider other)
    {
        if (sword != null) sword.BladeHit(other);
    }
}
