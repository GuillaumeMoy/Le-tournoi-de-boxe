using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Main menu: the title screen with PLAY / QUIT. PLAY loads the fight.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Scene to play")]
    public string gameScene = "SampleScene";

    [Header("Title screen")]
    public CanvasGroup menuGroup;
    public RectTransform title;
    public TMP_Text pressText;         // blinking hint
    public Button playButton;
    public Button quitButton;

    // The fight scene checks this: started without the menu (e.g. Play pressed in SampleScene) = go to the menu first
    public static bool Seen;

    // Static values survive between Play presses when Unity's domain reload is off
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSeen() { Seen = false; }

    void Start()
    {
        Seen = true;
        Time.timeScale = 1f;   // coming back from a paused game over screen

        if (playButton != null) playButton.onClick.AddListener(Play);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);

        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        // No loading screen: the title screen shows right away
        Show(menuGroup, 1f);

        // Title slams in
        if (title != null)
        {
            for (float f = 0f; f < 1f; f += Time.deltaTime / 0.35f)
            {
                title.localScale = Vector3.one * Mathf.LerpUnclamped(2f, 1f, EaseOutBack(f));
                yield return null;
            }
            title.localScale = Vector3.one;
        }
    }

    void Update()
    {
        // Blinking hint, retro arcade style
        if (pressText != null)
            pressText.alpha = Mathf.PingPong(Time.time * 1.5f, 1f) > 0.35f ? 1f : 0.15f;
    }

    public void Play()
    {
        if (playButton != null) playButton.interactable = false;
        SceneManager.LoadScene(gameScene);
    }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    static void Show(CanvasGroup g, float alpha)
    {
        if (g == null) return;
        g.alpha = alpha;
        g.interactable = alpha > 0.99f;
        g.blocksRaycasts = alpha > 0.01f;
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }
}
