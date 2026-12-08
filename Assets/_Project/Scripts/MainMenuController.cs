using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] string gameTitle = "ПЕПЕЛ И КРОВЬ";
    [SerializeField] string subtitle = "кооперативная метроидвания";

    class SlotRow
    {
        public Text info;
        public Button cont;
        public Button del;
        public Text delLabel;
    }

    static readonly Color TextColor = new Color(0.82f, 0.90f, 0.96f);
    static readonly Color SoftColor = new Color(0.60f, 0.72f, 0.82f);
    static readonly Color AccentColor = new Color(1f, 0.80f, 0.50f);
    static Font menuFont;

    Canvas canvas;
    RectTransform uiRoot;
    GameObject mainPanel, playPanel, connectPanel, settingsPanel, currentPanel;
    Text playMessage, connectStatus, volumeText, fullscreenText;
    InputField codeInput;
    readonly SlotRow[] rows = new SlotRow[SaveSystem.SlotCount];
    int confirmDeleteSlot = -1;
    float confirmDeleteUntil;

    void Awake()
    {
        Time.timeScale = 1f;
        GameSettings.Load();
        GameSettings.Apply();
        GameSession.EndSession();
        UIFactory.EnsureEventSystem();
        BuildUI();
        ShowPanel(mainPanel);
    }

    void Update()
    {
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back && currentPanel != mainPanel) ShowPanel(mainPanel);

        if (confirmDeleteSlot >= 0 && Time.unscaledTime > confirmDeleteUntil)
        {
            confirmDeleteSlot = -1;
            if (currentPanel == playPanel) RefreshSlots();
        }
    }

    // ---------- Построение интерфейса ----------

    void BuildUI()
    {
        canvas = UIFactory.CreateCanvas("MenuCanvas", 0);

        var bgRt = UIFactory.CreateRect("Background", canvas.transform);
        UIFactory.Stretch(bgRt);
        var bg = bgRt.gameObject.AddComponent<MenuBackground>();
        bg.Build(bgRt);

        uiRoot = UIFactory.CreateRect("UI", canvas.transform);
        UIFactory.Stretch(uiRoot);

        BuildTitle();
        BuildMainPanel();
        BuildPlayPanel();
        BuildConnectPanel();
        BuildSettingsPanel();

        var version = UIFactory.CreateText(uiRoot, "Version", "ПРОТОТИП v0.1", 22,
            new Color(0.5f, 0.6f, 0.7f, 0.8f), TextAnchor.LowerRight);
        UIFactory.Place(version.rectTransform, 0.70f, 0.02f, 0.98f, 0.06f);
    }

    Font MenuFont
    {
        get
        {
            if (menuFont == null) menuFont = UIFactory.DefaultFont;
            return menuFont;
        }
    }

    Text StyleMenuText(Text text, int fontSize, Color color, TextAnchor alignment, FontStyle style = FontStyle.Normal)
    {
        text.font = MenuFont;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    void BuildTitle()
    {
        var title = StyleMenuText(UIFactory.CreateText(uiRoot, "Title", gameTitle, 104, new Color(0.88f, 0.93f, 1f),
            TextAnchor.LowerLeft), 112, new Color(0.86f, 0.93f, 0.98f), TextAnchor.LowerLeft, FontStyle.Bold);
        UIFactory.Place(title.rectTransform, 0.06f, 0.76f, 0.72f, 0.93f);
        var shadow = title.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(5f, -5f);

    }

    RectTransform CreatePanel(string name, string heading, Vector2 min, Vector2 max)
    {
        var rt = UIFactory.CreateRect(name, uiRoot);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        if (!string.IsNullOrEmpty(heading))
        {
            var h = UIFactory.CreateText(rt, "Heading", heading, 44, SoftColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            StyleMenuText(h, 48, new Color(0.86f, 0.93f, 0.98f), TextAnchor.MiddleLeft, FontStyle.Bold);
            var headingShadow = h.gameObject.AddComponent<Shadow>();
            headingShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            headingShadow.effectDistance = new Vector2(3f, -3f);
            var le = h.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 64f;
        }
        return rt;
    }

    Text CreateLayoutText(RectTransform parent, string name, string content, int size, Color color, float height)
    {
        var t = UIFactory.CreateText(parent, name, content, size, color, TextAnchor.MiddleLeft);
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        return t;
    }

    RectTransform CreateRow(RectTransform parent, float height)
    {
        var row = UIFactory.CreateRect("Row", parent);
        var le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        return row;
    }

    void BuildMainPanel()
    {
        var rt = CreatePanel("MainPanel", null, new Vector2(0.06f, 0.12f), new Vector2(0.43f, 0.66f));
        mainPanel = rt.gameObject;
        var layout = rt.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;

        StyleMainButton(UIFactory.CreateButton(rt, "ИГРАТЬ", 54, () => ShowPanel(playPanel), true, 78f));
        StyleMainButton(UIFactory.CreateButton(rt, "ПОДКЛЮЧИТЬСЯ К ИГРЕ", 54, () => ShowPanel(connectPanel), true, 78f));
        StyleMainButton(UIFactory.CreateButton(rt, "НАСТРОЙКИ", 54, () => ShowPanel(settingsPanel), true, 78f));
        StyleMainButton(UIFactory.CreateButton(rt, "ВЫХОД", 54, Quit, true, 78f));
    }

    void StyleMainButton(Button button)
    {
        var text = button.GetComponent<Text>();
        StyleMenuText(text, 54, new Color(0.86f, 0.93f, 0.98f), TextAnchor.MiddleLeft);
        text.fontStyle = FontStyle.Normal;
        var shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(3f, -3f);

        var colors = button.colors;
        colors.normalColor = new Color(0.86f, 0.93f, 0.98f, 1f);
        colors.highlightedColor = new Color(1f, 0.82f, 0.50f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.pressedColor = new Color(0.85f, 0.42f, 0.16f, 1f);
        button.colors = colors;
    }

    void BuildPlayPanel()
    {
        var rt = CreatePanel("PlayPanel", "ИГРАТЬ", new Vector2(0.06f, 0.04f), new Vector2(0.50f, 0.70f));
        playPanel = rt.gameObject;

        UIFactory.CreateButton(rt, "НОВАЯ ИГРА", 44, OnNewGame, true, 70f);
        for (int i = 0; i < SaveSystem.SlotCount; i++) rows[i] = BuildSlotRow(rt, i);

        playMessage = CreateLayoutText(rt, "Message", "", 24, AccentColor, 40f);
        UIFactory.CreateButton(rt, "НАЗАД", 40, () => ShowPanel(mainPanel), true, 60f);
    }

    SlotRow BuildSlotRow(RectTransform parent, int slot)
    {
        var rowRt = UIFactory.CreateRect("Slot" + (slot + 1), parent);
        var le = rowRt.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 100f;
        le.minHeight = 100f;

        var bg = rowRt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.06f, 0.09f, 0.62f);
        bg.raycastTarget = false;

        var row = new SlotRow();

        row.info = UIFactory.CreateText(rowRt, "Info", "", 22, TextColor, TextAnchor.MiddleLeft);
        UIFactory.Place(row.info.rectTransform, 0f, 0f, 0.60f, 1f);
        row.info.rectTransform.offsetMin = new Vector2(20f, 6f);
        row.info.rectTransform.offsetMax = new Vector2(0f, -6f);

        int s = slot;
        row.cont = UIFactory.CreateButton(rowRt, "ПРОДОЛЖИТЬ", 28, () => OnContinue(s), false);
        UIFactory.Place((RectTransform)row.cont.transform, 0.61f, 0.2f, 0.83f, 0.8f);

        row.del = UIFactory.CreateButton(rowRt, "УДАЛИТЬ", 24, () => OnDelete(s), false);
        UIFactory.Place((RectTransform)row.del.transform, 0.84f, 0.2f, 0.99f, 0.8f);
        row.delLabel = row.del.GetComponent<Text>();

        return row;
    }

    void BuildConnectPanel()
    {
        var rt = CreatePanel("ConnectPanel", "ПОДКЛЮЧИТЬСЯ К ИГРЕ", new Vector2(0.06f, 0.14f), new Vector2(0.46f, 0.68f));
        connectPanel = rt.gameObject;

        CreateLayoutText(rt, "Hint", "Введите код сессии, который виден у напарника в его слоте сохранения.", 26, SoftColor, 80f);

        codeInput = UIFactory.CreateInputField(rt, "КОД СЕССИИ", 40, 6);
        var le = codeInput.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 80f;
        le.minHeight = 80f;

        UIFactory.CreateButton(rt, "ПОДКЛЮЧИТЬСЯ", 44, OnConnect, true, 70f);
        connectStatus = CreateLayoutText(rt, "Status", "", 24, AccentColor, 90f);
        UIFactory.CreateButton(rt, "НАЗАД", 40, () => ShowPanel(mainPanel), true, 60f);
    }

    void BuildSettingsPanel()
    {
        var rt = CreatePanel("SettingsPanel", "НАСТРОЙКИ", new Vector2(0.06f, 0.04f), new Vector2(0.50f, 0.70f));
        settingsPanel = rt.gameObject;

        // Громкость
        var volRow = CreateRow(rt, 70f);
        var volLabel = UIFactory.CreateText(volRow, "Label", "Громкость", 34, TextColor, TextAnchor.MiddleLeft);
        UIFactory.Place(volLabel.rectTransform, 0f, 0f, 0.45f, 1f);
        var minus = UIFactory.CreateButton(volRow, "-", 52, () => ChangeVolume(-1), false);
        UIFactory.Place((RectTransform)minus.transform, 0.50f, 0.1f, 0.60f, 0.9f);
        volumeText = UIFactory.CreateText(volRow, "Value", "", 34, AccentColor, TextAnchor.MiddleCenter);
        UIFactory.Place(volumeText.rectTransform, 0.60f, 0f, 0.78f, 1f);
        var plus = UIFactory.CreateButton(volRow, "+", 52, () => ChangeVolume(1), false);
        UIFactory.Place((RectTransform)plus.transform, 0.78f, 0.1f, 0.88f, 0.9f);

        // Полный экран
        var fsRow = CreateRow(rt, 70f);
        var fsLabel = UIFactory.CreateText(fsRow, "Label", "Полный экран", 34, TextColor, TextAnchor.MiddleLeft);
        UIFactory.Place(fsLabel.rectTransform, 0f, 0f, 0.45f, 1f);
        var fsButton = UIFactory.CreateButton(fsRow, "ДА", 36, ToggleFullscreen, false);
        UIFactory.Place((RectTransform)fsButton.transform, 0.50f, 0.1f, 0.78f, 0.9f);
        fullscreenText = fsButton.GetComponent<Text>();

        // Управление
        string controls =
            "<b>УПРАВЛЕНИЕ</b>\n" +
            "Игрок 1: A / D бег, Пробел прыжок, Левый Shift рывок, J удар\n" +
            "Игрок 2: стрелки влево и вправо бег, стрелка вверх прыжок, Правый Shift рывок, Правый Ctrl или / удар\n" +
            "Геймпад (игрок 1): левый стик, A прыжок, B рывок, X удар\n" +
            "Esc: пауза";
        CreateLayoutText(rt, "Controls", controls, 24, SoftColor, 260f);

        UIFactory.CreateButton(rt, "НАЗАД", 40, () => ShowPanel(mainPanel), true, 60f);
        UpdateSettingsTexts();
    }

    // ---------- Панели ----------

    void ShowPanel(GameObject panel)
    {
        mainPanel.SetActive(false);
        playPanel.SetActive(false);
        connectPanel.SetActive(false);
        settingsPanel.SetActive(false);

        panel.SetActive(true);
        currentPanel = panel;

        if (panel == playPanel)
        {
            playMessage.text = "";
            RefreshSlots();
        }
        if (panel == connectPanel) connectStatus.text = "";

        StartCoroutine(SelectFirst(panel));
    }

    IEnumerator SelectFirst(GameObject panel)
    {
        yield return null;
        if (EventSystem.current == null || panel == null || !panel.activeInHierarchy) yield break;
        var first = panel.GetComponentInChildren<Selectable>();
        if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    // ---------- Играть и слоты ----------

    void RefreshSlots()
    {
        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            var row = rows[i];
            bool exists = SaveSystem.Exists(i);
            SaveData data = exists ? SaveSystem.Load(i) : null;

            if (!exists)
            {
                row.info.text = "<size=30><b>СЛОТ " + (i + 1) + "</b></size>\nпусто";
                row.cont.gameObject.SetActive(false);
                row.del.gameObject.SetActive(false);
            }
            else if (data == null)
            {
                row.info.text = "<size=30><b>СЛОТ " + (i + 1) + "</b></size>\nсохранение повреждено";
                row.cont.gameObject.SetActive(false);
                row.del.gameObject.SetActive(true);
            }
            else
            {
                row.info.text = FormatSlot(i, data);
                row.cont.gameObject.SetActive(true);
                row.del.gameObject.SetActive(true);
            }

            row.delLabel.text = confirmDeleteSlot == i ? "ТОЧНО?" : "УДАЛИТЬ";
        }
    }

    string FormatSlot(int index, SaveData d)
    {
        var span = System.TimeSpan.FromSeconds(d.playTimeSeconds);
        string time = string.Format("{0:00}:{1:00}:{2:00}", (int)span.TotalHours, span.Minutes, span.Seconds);
        string saved = new System.DateTime(d.lastSavedUtcTicks, System.DateTimeKind.Utc)
            .ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        string abilities = d.dashUnlocked ? "рывок" : "нет";

        return "<size=30><b>СЛОТ " + (index + 1) + " · " + GameSession.SceneDisplayName(d.sceneName) + "</b></size>\n" +
               "Время игры " + time + " · Способности: " + abilities + "\n" +
               "Сохранено " + saved + " · Код: " + d.sessionId;
    }

    void OnNewGame()
    {
        int free = -1;
        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            if (!SaveSystem.Exists(i)) { free = i; break; }
        }

        if (free < 0)
        {
            playMessage.text = "Все 3 слота заняты. Удалите одно из сохранений.";
            return;
        }

        string error;
        if (!GameSession.NewGame(free, out error)) playMessage.text = error;
    }

    void OnContinue(int slot)
    {
        string error;
        if (!GameSession.Continue(slot, out error)) playMessage.text = error;
    }

    void OnDelete(int slot)
    {
        if (confirmDeleteSlot == slot && Time.unscaledTime <= confirmDeleteUntil)
        {
            SaveSystem.Delete(slot);
            confirmDeleteSlot = -1;
            playMessage.text = "Сохранение удалено.";
            RefreshSlots();
            StartCoroutine(SelectFirst(playPanel));
            return;
        }

        confirmDeleteSlot = slot;
        confirmDeleteUntil = Time.unscaledTime + 3f;
        playMessage.text = "Нажмите УДАЛИТЬ ещё раз для подтверждения.";
        RefreshSlots();
    }

    // ---------- Подключение ----------

    void OnConnect()
    {
        string code = codeInput.text.Trim();
        if (code.Length < 6)
        {
            connectStatus.text = "Введите код из 6 символов.";
            return;
        }
        connectStatus.text = "Онлайн-режим пока в разработке: подключение по коду заработает в одном из следующих шагов.";
    }

    // ---------- Настройки ----------

    void ChangeVolume(int delta)
    {
        GameSettings.Volume = Mathf.Clamp(GameSettings.Volume + delta, 0, 10);
        GameSettings.Apply();
        GameSettings.Save();
        UpdateSettingsTexts();
    }

    void ToggleFullscreen()
    {
        GameSettings.Fullscreen = !GameSettings.Fullscreen;
        GameSettings.Apply();
        GameSettings.Save();
        UpdateSettingsTexts();
    }

    void UpdateSettingsTexts()
    {
        volumeText.text = (GameSettings.Volume * 10) + "%";
        fullscreenText.text = GameSettings.Fullscreen ? "ДА" : "НЕТ";
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
