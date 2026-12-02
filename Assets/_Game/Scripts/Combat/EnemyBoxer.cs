using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Who the player is fighting this round: the 5 opponents (name, sprites, strength).
/// Also turns the enemy to always face the player and picks its pose (normal / punch / block).
/// Put this on the enemy next to EnemyHealth, EnemyAttack and EnemyMovement.
/// The RoundManager calls Setup(round) at the start of every round.
/// </summary>
public class EnemyBoxer : MonoBehaviour
{
    [System.Serializable]
    public class Opponent
    {
        public string name = "Boxer";
        public string barName = "BOXER";   // short name written on the health bar
        [Header("Sprites (all drawn facing RIGHT)")]
        public Sprite normal;
        public Sprite block;
        public Sprite punch1;   // arm fully out
        public Sprite punch2;   // arm half out
        [Header("Strength")]
        public int health = 100;
        public int damage = 10;
        public float timeBetweenPunches = 2f;
        [Tooltip("Yellow warning before the punch lands. Longer = easier to dodge or block")]
        public float windUpTime = 0.4f;
        public float approachSpeed = 3f;
        [Tooltip("Chance (each second) to raise the guard: hits do only 40% damage while it's up")]
        [Range(0f, 1f)] public float blockChance = 0f;
        [Tooltip("Chance to throw the guard up the moment the player punches")]
        [Range(0f, 1f)] public float reactBlockChance = 0f;
        [Tooltip("Chance (each second) to suddenly step back")]
        [Range(0f, 1f)] public float retreatChance = 0f;
    }

    public Opponent[] opponents;

    [Header("Found automatically if left empty")]
    public Transform player;
    public SpriteRenderer spriteRenderer;

    [Tooltip("The name on the enemy's health bar")]
    public TMP_Text nameText;

    [Header("Story message (steroid side effects)")]
    public TMP_Text messageText;
    [TextArea]
    public string steroidsMessage = "EFFETS SECONDAIRES DES STÉROÏDES !\nTu deviens lent et tu perds de la vie chaque seconde...";
    [TextArea]
    public string steroidsLoseMessage = "LES STÉROÏDES T'ONT DÉTRUIT.\nIL N'Y A PAS DE RACCOURCI DANS LA VIE.";

    public Opponent Current { get; private set; }

    // Guard up: the player's punches do only 40% damage and the enemy can't punch
    public bool IsGuarding => guardTimer > 0f;
    public const float GuardDamageMultiplier = 0.4f;   // enemy guard stops only 60%
    private float guardTimer;
    private float guardCheckTimer;
    private float guardCooldown;   // short gap after each guard so the enemy can't block forever

    private EnemyHealth health;
    private EnemyAttack attack;
    private EnemyMovement movement;
    private float punchPoseTimer;
    private float blockPoseTimer;
    private Coroutine messageRoutine;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        attack = GetComponent<EnemyAttack>();
        movement = GetComponent<EnemyMovement>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (player == null)
        {
            PlayerHealth p = FindFirstObjectByType<PlayerHealth>();
            if (p != null)
                player = p.transform;
        }

        if (messageText != null)
            messageText.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        if (attack != null)
            attack.Punched += OnPunched;
    }

    void OnDisable()
    {
        if (attack != null)
            attack.Punched -= OnPunched;
    }

    // round 1 = index 0
    public void Setup(int index)
    {
        if (opponents == null || opponents.Length == 0)
            return;

        Current = opponents[Mathf.Clamp(index, 0, opponents.Length - 1)];
        punchPoseTimer = 0f;
        blockPoseTimer = 0f;
        guardTimer = 0f;
        guardCheckTimer = 1f;
        guardCooldown = 0f;

        if (spriteRenderer != null)
            spriteRenderer.sprite = Current.normal;

        if (nameText != null)
            nameText.text = Current.barName;

        if (health != null)
            health.SetMaxHealth(Current.health);

        if (attack != null)
        {
            attack.damage = Current.damage;
            attack.timeBetweenPunches = Current.timeBetweenPunches;
            attack.windUpTime = Current.windUpTime;
        }

        if (movement != null)
        {
            movement.approachSpeed = Current.approachSpeed;
            movement.randomRetreatChance = Current.retreatChance;
        }

        // On steroids: warn about the side effects, and the game over screen explains what killed you
        bool steroids = PlayerPowerups.Instance != null && PlayerPowerups.Instance.SideEffects;
        GameOverUI.NextSubtitle = steroids ? steroidsLoseMessage : null;
        if (steroids)
            ShowMessage(steroidsMessage);
    }

    void OnPunched()
    {
        punchPoseTimer = 0.3f;
    }

    void ShowMessage(string text)
    {
        if (messageText == null)
            return;
        if (messageRoutine != null)
            StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text));
    }

    IEnumerator MessageRoutine(string text)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSeconds(3f);
        messageText.gameObject.SetActive(false);
        messageRoutine = null;
    }

    // Once a second, maybe raise the guard for a moment (never in the middle of a punch)
    void UpdateGuard()
    {
        guardTimer -= Time.deltaTime;
        guardCooldown -= Time.deltaTime;
        if (!RoundManager.FightIsOn || IsGuarding || (attack != null && attack.IsWindingUp))
            return;

        guardCheckTimer -= Time.deltaTime;
        if (guardCheckTimer > 0f)
            return;

        guardCheckTimer = 1f;
        if (Random.value < Current.blockChance)
            RaiseGuard(Random.Range(0.6f, 1.1f));
    }

    void RaiseGuard(float seconds)
    {
        if (guardCooldown > 0f)
            return;
        guardTimer = seconds;
        guardCooldown = seconds + 0.5f;
    }

    // Called by the player's punch: true = this punch hits the guard.
    // The enemy may throw its guard up just in time (not while winding up its own punch).
    public bool BlocksPunch()
    {
        if (IsGuarding)
            return true;
        if (Current == null || (attack != null && attack.IsWindingUp))
            return false;
        if (Random.value < Current.reactBlockChance)
            RaiseGuard(0.45f);
        return IsGuarding;
    }

    void LateUpdate()
    {
        if (spriteRenderer == null || Current == null)
            return;

        // Always face the player (sprites are drawn facing right)
        if (player != null)
            spriteRenderer.flipX = player.position.x < transform.position.x;

        punchPoseTimer -= Time.deltaTime;
        blockPoseTimer -= Time.deltaTime;
        UpdateGuard();

        Sprite pose = Current.normal;
        if ((blockPoseTimer > 0f || IsGuarding) && Current.block != null)
            pose = Current.block;
        else if (attack != null && attack.IsWindingUp && Current.punch2 != null)
            pose = Current.punch2;              // pulling the arm back
        else if (punchPoseTimer > 0f && Current.punch1 != null)
            pose = Current.punch1;              // the punch lands

        spriteRenderer.sprite = pose;
    }
}
