using UnityEngine;

public class BoxerAttack : MonoBehaviour
{
    private Animator animator;
    private bool isPunching = false;

    // Hold the right mouse button to block: hits hurt much less
    public bool IsBlocking { get; private set; }

    public Collider2D punchHitbox;

    [Header("Punch speed (lower = slower = harder)")]
    public float punchAnimSpeed = 0.75f;
    [Tooltip("Wait this long after a punch before the next one")]
    public float punchCooldown = 0.3f;
    private float nextPunchTime;

    void Start()
    {
        animator = GetComponent<Animator>();

        if (punchHitbox != null)
            punchHitbox.enabled = false;
    }

    void Update()
    {
        IsBlocking = Input.GetMouseButton(1) && !isPunching;
        animator.SetBool("Block", IsBlocking);

        // Only the punch is slowed down (steroids make it really slow)
        PlayerPowerups power = PlayerPowerups.Instance;
        float speed = punchAnimSpeed * (power != null && power.SideEffects ? power.steroidsPunchSpeed : 1f);
        animator.speed = isPunching ? speed : 1f;

        if (Input.GetMouseButtonDown(0) && !isPunching && !IsBlocking && Time.time >= nextPunchTime)
        {
            isPunching = true;
            animator.SetTrigger("Punch");
        }
    }

    // Controls get turned off during the countdown/shop: drop the guard
    void OnDisable()
    {
        IsBlocking = false;
        if (animator != null)
            animator.SetBool("Block", false);
    }

    public void EnablePunchHitbox()
    {
        if (punchHitbox != null)
        {
            punchHitbox.enabled = true;
            PunchHitbox fist = punchHitbox.GetComponent<PunchHitbox>();
            if (fist != null)
                fist.StartPunch();
        }
    }

    public void DisablePunchHitbox()
    {
        if (punchHitbox != null)
            punchHitbox.enabled = false;
    }

    public void PunchFinished()
    {
        isPunching = false;
        nextPunchTime = Time.time + punchCooldown;
    }
}

