using UnityEngine;

// Slowly spins and bobs an object (used for the golden key in the Escape Scene).
public class FloatSpin : MonoBehaviour
{
    public float spinSpeed = 40f;     // degrees per second
    public float bobHeight = 0.15f;
    public float bobSpeed = 1.2f;
    Vector3 start;

    void Start() { start = transform.position; }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }
}
