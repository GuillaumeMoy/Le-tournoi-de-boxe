using UnityEngine;

// Gently grows and shrinks a UI element so it catches the eye (the steroid promo badge)
public class Pulse : MonoBehaviour
{
    public float amount = 0.08f;
    public float speed = 6f;

    void Update()
    {
        // unscaled: the shop can be open while the game is paused
        transform.localScale = Vector3.one * (1f + amount * Mathf.Sin(Time.unscaledTime * speed));
    }
}
