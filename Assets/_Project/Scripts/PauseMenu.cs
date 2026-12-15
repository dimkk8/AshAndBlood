using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Пауза по Esc (или Start на геймпаде). Добавляется в игровые сцены автоматически.
public class PauseMenu : MonoBehaviour
{
    Canvas canvas;
    GameObject panel;
    bool paused;
    float prevTimeScale = 1f;
    readonly List<PlayerController> disabledPlayers = new List<PlayerController>();

    void Update()
    {
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                       || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!pressed) return;

        if (paused) Resume();
        else Pause();
    }

    void OnDestroy()
    {
        if (paused) Time.timeScale = 1f;
    }

    void BuildUI()
    {
        canvas = UIFactory.CreateCanvas("PauseCanvas", 100);
        canvas.transform.SetParent(transform, false);

        var dim = UIFactory.CreateImage(canvas.transform, "Dim", new Color(0f, 0.02f, 0.04f, 0.72f));
        UIFactory.Stretch(dim.rectTransform);
        panel = dim.gameObject;

        var box = UIFactory.CreateRect("Box", panel.transform);
        UIFactory.Place(box, 0.30f, 0.25f, 0.70f, 0.75f);

        var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var title = UIFactory.CreateText(box, "Title", "ПАУЗА", 80, new Color(0.88f, 0.93f, 1f),
            TextAnchor.MiddleCenter, FontStyle.Bold);
        title.font = UIFactory.TitleFont;
        var le = title.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 110f;

        UIFactory.CreateButton(box, "ПРОДОЛЖИТЬ", 48, Resume, false, 76f);
        UIFactory.CreateButton(box, "В ГЛАВНОЕ МЕНЮ", 48, ExitToMenu, false, 76f);
        UIFactory.CreateButton(box, "ВЫЙТИ ИЗ ИГРЫ", 48, QuitGame, false, 76f);

        panel.SetActive(false);
    }

    void Pause()
    {
        if (canvas == null) BuildUI();
        UIFactory.EnsureEventSystem();

        paused = true;
        prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        // Пока пауза, игроки не принимают ввод
        disabledPlayers.Clear();
        foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (!p.enabled) continue;
            p.enabled = false;
            disabledPlayers.Add(p);
        }

        panel.SetActive(true);
        StartCoroutine(SelectFirst());
    }

    void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = prevTimeScale <= 0f ? 1f : prevTimeScale;

        foreach (var p in disabledPlayers)
        {
            if (p != null) p.enabled = true;
        }
        disabledPlayers.Clear();

        panel.SetActive(false);
    }

    IEnumerator SelectFirst()
    {
        yield return null;
        if (EventSystem.current == null || panel == null) yield break;
        var first = panel.GetComponentInChildren<Selectable>();
        if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    void SaveProgress()
    {
        var runner = FindFirstObjectByType<GameSessionRunner>();
        if (runner != null) runner.SaveNow();
    }

    void ExitToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(GameSession.MenuScene))
        {
            Debug.LogWarning("[Pause] Сцена MainMenu не найдена в Build Settings. Запусти Tools → Setup → Build Main Menu.");
            return;
        }

        SaveProgress();
        paused = false;
        Time.timeScale = 1f;
        GameSession.EndSession();
        SceneManager.LoadScene(GameSession.MenuScene);
    }

    void QuitGame()
    {
        SaveProgress();
        paused = false;
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
