using UnityEngine;

// A tall column of light rays rising out of the rabbit hole, so the player knows where to go.
// Built by Tools > Madhouse > Add Light Beam To Tunnel. The ray layers slowly turn for a shimmer.
// The rays stay fully visible while Alice falls in. Once she is deep inside the tunnel
// (where the beam can't be seen any more) it is quietly switched off.
public class TunnelBeam : MonoBehaviour
{
    public Transform outerRays;
    public Transform innerRays;
    public float outerSpin = 6f;     // degrees per second
    public float innerSpin = -10f;

    [Tooltip("The rabbit-hole fall. The beam switches off once Alice is deep in the tunnel.")]
    public RabbitHoleFall fall;
    [Tooltip("How far below the top of the tunnel Alice must be before the beam is switched off.")]
    public float hideWhenThisFarDown = 15f;

    Transform player;

    void Update()
    {
        if (outerRays != null) outerRays.Rotate(0f, outerSpin * Time.deltaTime, 0f, Space.Self);
        if (innerRays != null) innerRays.Rotate(0f, innerSpin * Time.deltaTime, 0f, Space.Self);

        if (fall == null || !fall.HasStarted) return;

        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }
        if (player != null && player.position.y < transform.position.y - hideWhenThisFarDown)
            gameObject.SetActive(false);
    }
}
