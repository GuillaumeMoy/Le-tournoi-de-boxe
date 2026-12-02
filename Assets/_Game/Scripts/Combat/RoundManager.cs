using System.Collections;
using UnityEngine;
using TMPro;

// Round 1..5, a different boxer each round: ROUND X + name -> 3 2 1 -> fight -> enemy dies -> shop -> Next Round.
// Beating round 5 makes you the champion.
public class RoundManager : MonoBehaviour
{
    // True only while a fight is really happening (not during the 3-2-1 countdown or the shop).
    // The enemy's punch script checks this so it doesn't attack at the wrong time.
    public static bool FightIsOn { get; private set; } = true;

    // True during the last round (the champion). Steroid side effects only hit here.
    public static bool FinalFight { get; private set; }

    public EnemyHealth enemy;
    public EnemyBoxer enemyBoxer;     // who you fight each round (names, sprites, strength)
    public int lastRound = 5;
    public GameObject shopScreen;     // the shop canvas (Shop button, money, menu, Next Round)
    public onbuttondo shopMenu;       // opens/closes the shop menu
    public GameObject[] hideDuringShop; // e.g. the health bars
    public int round = 1;

    [Header("Next round")]
    public Transform player;
    public Behaviour[] playerControls;  // turned off during the countdown (movement, punching)
    public TMP_Text countdownText;

    [Header("Rewards")]
    public ShopManager shop;
    public int goldPerWin = 25;
    public PlayerHealth playerHealth;

    [Header("Cutscenes (drawings before and after the tournament)")]
    public CanvasGroup cutscene;              // full-screen panel, hidden at start
    public UnityEngine.UI.Image cutsceneImage;
    public Sprite introImage;
    public Sprite endingImage;

    private Vector3 playerStartPosition;
    private Coroutine countdown;

    void Awake()
    {
        if (enemy != null)
            enemy.Died += OnEnemyDied;
    }

    void Start()
    {
        // Always main menu first, then the story drawing, then the fight
        if (!MainMenuUI.Seen)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            return;
        }

        if (player != null)
            playerStartPosition = player.position;

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);

        if (shopScreen != null)
            shopScreen.SetActive(false);

        FinalFight = round >= lastRound;
        if (enemyBoxer != null)
            enemyBoxer.Setup(round - 1);

        // Story drawing first, then the first round's countdown
        countdown = StartCoroutine(IntroThenCountdown());
    }

    IEnumerator IntroThenCountdown()
    {
        SetPlayerControls(false);
        yield return ShowCutscene(introImage, true);
        yield return Countdown();
    }

    // Fades a drawing in over the whole screen and waits for a click or key. hideAfter = fade it back out.
    IEnumerator ShowCutscene(Sprite image, bool hideAfter)
    {
        if (cutscene == null || cutsceneImage == null || image == null)
            yield break;

        cutsceneImage.sprite = image;
        cutscene.alpha = 0f;
        cutscene.gameObject.SetActive(true);
        for (float e = 0f; e < 0.6f; e += Time.deltaTime)
        {
            cutscene.alpha = e / 0.6f;
            yield return null;
        }
        cutscene.alpha = 1f;

        yield return new WaitForSeconds(0.5f);   // so a click from just before doesn't skip it
        while (!Input.anyKeyDown)
            yield return null;

        if (!hideAfter)
            yield break;

        for (float e = 0f; e < 0.4f; e += Time.deltaTime)
        {
            cutscene.alpha = 1f - e / 0.4f;
            yield return null;
        }
        cutscene.gameObject.SetActive(false);
    }

    void OnEnemyDied()
    {
        SetPlayerControls(false); // no walking/punching while shopping
        if (shop != null)
            shop.AddGold(goldPerWin);
        if (round >= lastRound)
            StartCoroutine(BattleWon("CHAMPION !", false));   // beat the final boss: the end
        else
            StartCoroutine(BattleWon("VICTOIRE !", true)); // banner first, then the shop
    }

    // Big "BATTLE WON!" in the middle: slams in, shakes, flashes white, pulses, zooms out. Then opens the shop.
    IEnumerator BattleWon(string bannerText, bool openShop)
    {
        TMP_Text t = countdownText;   // reuse the big centered countdown text
        if (t != null)
        {
            RectTransform rt = t.rectTransform;
            Vector2 oldPos = rt.anchoredPosition, oldSize = rt.sizeDelta;
            TextWrappingModes oldWrap = t.textWrappingMode;
            float oldFont = t.fontSize;
            Color gold = t.color;

            // Dead center, box = 70% of the screen width, text shrinks to fit inside it
            Rect screen = ((RectTransform)t.canvas.rootCanvas.transform).rect;
            Vector2 home = Vector2.zero;
            rt.anchoredPosition = home;
            rt.sizeDelta = new Vector2(screen.width * 0.7f, screen.height * 0.35f);
            t.enableAutoSizing = true;
            t.fontSizeMin = 20f;
            t.fontSizeMax = 110f;

            t.text = bannerText;
            t.textWrappingMode = TextWrappingModes.NoWrap;   // keep it on one line
            t.outlineWidth = 0.25f;
            t.outlineColor = Color.black;
            t.gameObject.SetActive(true);

            // Slam in: from big and see-through down to normal size, with a little bounce
            for (float e = 0f; e < 0.35f; e += Time.deltaTime)
            {
                float k = e / 0.35f;
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.8f, 1f, EaseOutBack(k));
                t.alpha = k;
                yield return null;
            }

            // Impact: white flash and screen-shake style wobble that fades out
            for (float e = 0f; e < 0.3f; e += Time.deltaTime)
            {
                float k = 1f - e / 0.3f;
                t.color = Color.Lerp(gold, Color.white, k);
                rt.anchoredPosition = home + Random.insideUnitCircle * 25f * k;
                rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-5f, 5f) * k);
                yield return null;
            }
            t.color = gold;
            rt.anchoredPosition = home;

            // Hold: gentle pulse and sway
            for (float e = 0f; e < 1.3f; e += Time.deltaTime)
            {
                rt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(e * 10f));
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(e * 3f) * 3f);
                yield return null;
            }

            // Zoom out and fade
            for (float e = 0f; e < 0.25f; e += Time.deltaTime)
            {
                float k = e / 0.25f;
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, k);
                t.alpha = 1f - k;
                yield return null;
            }

            // Put the text back the way the countdown expects it
            t.gameObject.SetActive(false);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = oldPos;
            rt.sizeDelta = oldSize;
            t.enableAutoSizing = false;
            t.fontSize = oldFont;   // auto-size changed it; countdown needs its own size back
            t.textWrappingMode = oldWrap;
            t.alpha = 1f;
        }

        SetFightUI(false);

        if (!openShop)
        {
            // Game finished: leave a final message on screen
            if (t != null)
            {
                t.enableAutoSizing = true;
                t.rectTransform.sizeDelta = new Vector2(((RectTransform)t.canvas.rootCanvas.transform).rect.width * 0.8f, 300f);
                t.textWrappingMode = TextWrappingModes.NoWrap;   // one line, same look as the CHAMPION ! banner
                t.fontSizeMax = 110f;
                t.text = "TU ES LE CHAMPION !";
                t.gameObject.SetActive(true);
            }

            // Ending drawing: all the bills are paid. Click to go back to the main menu.
            if (endingImage != null && cutscene != null)
            {
                yield return new WaitForSeconds(2.5f);
                yield return ShowCutscene(endingImage, false);
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
            yield break;
        }

        if (shopScreen != null)
            shopScreen.SetActive(true);
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }

    void SetFightUI(bool visible)
    {
        if (hideDuringShop == null)
            return;
        foreach (var go in hideDuringShop)
            if (go != null)
                go.SetActive(visible);
    }

    // Hooked to the Next Round button
    public void NextRound()
    {
        if (countdown != null)
            return; // already counting down

        if (shopMenu != null)
            shopMenu.CloseMenu();

        if (shopScreen != null)
            shopScreen.SetActive(false);
        SetFightUI(true);

        round++;
        FinalFight = round >= lastRound;
        Debug.Log("Ronde " + round);

        if (enemyBoxer != null)
            enemyBoxer.Setup(round - 1);   // next opponent (sets its health too)

        if (enemy != null)
            enemy.ResetHealth();

        if (playerHealth != null)
            playerHealth.ResetHealth();

        ResetPlayer();
        countdown = StartCoroutine(Countdown());
    }

    void ResetPlayer()
    {
        if (player == null)
            return;

        player.position = playerStartPosition;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = playerStartPosition;
            rb.linearVelocity = Vector2.zero;
        }
    }

    IEnumerator Countdown()
    {
        SetPlayerControls(false);

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);

            // "ROUND 2" on one line, small enough to fit (the names are already above the health bars)
            countdownText.textWrappingMode = TextWrappingModes.NoWrap;
            countdownText.text = "<size=70%>RONDE " + round + "</size>";
            yield return new WaitForSeconds(2f);

            for (int i = 3; i >= 1; i--)
            {
                countdownText.text = i.ToString();
                yield return new WaitForSeconds(1f);
            }
            countdownText.text = "BOXE !";
        }

        SetPlayerControls(true);
        yield return new WaitForSeconds(0.7f);

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
        countdown = null;
    }

    void SetPlayerControls(bool on)
    {
        FightIsOn = on;   // lets the enemy know whether it may attack

        if (playerControls == null)
            return;
        foreach (var b in playerControls)
            if (b != null)
                b.enabled = on;
    }
}
