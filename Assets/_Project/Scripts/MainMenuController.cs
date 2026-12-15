using System.Collections;
using System.Collections.Generic;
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
        public Button edit;
        public Text editLabel;
        public InputField nameInput;
    }

    static readonly Color TextColor = new Color(0.82f, 0.90f, 0.96f);
    static readonly Color SoftColor = new Color(0.60f, 0.72f, 0.82f);
    static readonly Color AccentColor = new Color(1f, 0.80f, 0.50f);
    static Font menuFont;
    static Font titleFont;
    static Font boldFont;

    Canvas canvas;
    RectTransform uiRoot;
    GameObject mainPanel, playPanel, connectPanel, settingsPanel, currentPanel;
    Text playMessage, connectStatus, volumeText, fullscreenText;
    InputField codeInput, newGameNameInput;
    const int SlotNameLimit = 16;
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
            if (menuFont == null) menuFont = UIFactory.BodyFont;
            return menuFont;
        }
    }

    Font TitleFont
    {
        get
        {
            if (titleFont == null) titleFont = UIFactory.TitleFont;
            return titleFont;
        }
    }

    Font BoldFont
    {
        get
        {
            if (boldFont == null) boldFont = UIFactory.BoldFont;
            return boldFont;
        }
    }

    Text StyleMenuText(Text text, int fontSize, Color color, TextAnchor alignment, FontStyle style = FontStyle.Normal)
    {
        text.font = style == FontStyle.Bold ? BoldFont : MenuFont;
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
        title.font = TitleFont;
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
            h.font = TitleFont;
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
        text.font = BoldFont;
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
        var rt = CreatePanel("PlayPanel", "ИГРАТЬ", new Vector2(0.16f, 0.04f), new Vector2(0.84f, 0.84f));
        playPanel = rt.gameObject;

        newGameNameInput = UIFactory.CreateInputField(rt, "ИМЯ НОВОЙ ИГРЫ", 30, SlotNameLimit);
        var newGameNameLayout = newGameNameInput.gameObject.AddComponent<LayoutElement>();
        newGameNameLayout.preferredHeight = 70f;
        newGameNameLayout.minHeight = 70f;
        newGameNameInput.onValueChanged.AddListener(value =>
        {
            string clean = SanitizeSlotName(value);
            if (clean != value) newGameNameInput.text = clean;
        });
        var newGame = UIFactory.CreateButton(rt, "НОВАЯ ИГРА", 50, OnNewGame, false, 84f);
        var newGameLayout = newGame.gameObject.GetComponent<LayoutElement>();
        newGameLayout.minWidth = 420f;
        newGameLayout.preferredWidth = 420f;
        for (int i = 0; i < SaveSystem.SlotCount; i++) rows[i] = BuildSlotRow(rt, i);

        playMessage = CreateLayoutText(rt, "Message", "", 26, AccentColor, 44f);
        UIFactory.CreateButton(rt, "НАЗАД", 40, () => ShowPanel(mainPanel), false, 64f);
    }

    SlotRow BuildSlotRow(RectTransform parent, int slot)
    {
        var rowRt = UIFactory.CreateRect("Slot" + (slot + 1), parent);
        var le = rowRt.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 122f;
        le.minHeight = 122f;

        var bg = rowRt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.06f, 0.09f, 0.72f);
        bg.raycastTarget = false;

        var row = new SlotRow();
        row.info = UIFactory.CreateText(rowRt, "Info", "", 25, TextColor, TextAnchor.MiddleLeft);
        UIFactory.Place(row.info.rectTransform, 0f, 0f, 0.42f, 1f);
        row.info.rectTransform.offsetMin = new Vector2(24f, 10f);
        row.info.rectTransform.offsetMax = new Vector2(-8f, -10f);

        int s = slot;
        row.nameInput = UIFactory.CreateInputField(rowRt, "Имя слота", 25, SlotNameLimit);
        row.nameInput.contentType = InputField.ContentType.Standard;
        row.nameInput.characterValidation = InputField.CharacterValidation.None;
        UIFactory.Place(row.nameInput.GetComponent<RectTransform>(), 0.02f, 0.18f, 0.40f, 0.82f);
        row.nameInput.gameObject.SetActive(false);
        row.nameInput.onValueChanged.AddListener(value =>
        {
            string clean = SanitizeSlotName(value);
            if (clean != value) row.nameInput.text = clean;
        });

        row.edit = UIFactory.CreateButton(rowRt, "ИЗМЕНИТЬ", 22, () => ToggleSlotNameEdit(s), false);
        UIFactory.Place((RectTransform)row.edit.transform, 0.43f, 0.22f, 0.59f, 0.78f);
        row.editLabel = row.edit.GetComponent<Text>();

        row.cont = UIFactory.CreateButton(rowRt, "ПРОДОЛЖИТЬ", 22, () => OnContinue(s), false);
        UIFactory.Place((RectTransform)row.cont.transform, 0.60f, 0.22f, 0.82f, 0.78f);

        row.del = UIFactory.CreateButton(rowRt, "УДАЛИТЬ", 22, () => OnDelete(s), false);
        UIFactory.Place((RectTransform)row.del.transform, 0.83f, 0.22f, 0.98f, 0.78f);
        row.delLabel = row.del.GetComponent<Text>();

        return row;
    }

    void BuildConnectPanel()
    {
        var rt = CreatePanel("ConnectPanel", "ПОДКЛЮЧИТЬСЯ К ИГРЕ", new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.78f));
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
        var rt = CreatePanel("SettingsPanel", "НАСТРОЙКИ", new Vector2(0.16f, 0.04f), new Vector2(0.84f, 0.84f));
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

        BuildControlsCard(rt);

        UIFactory.CreateButton(rt, "НАЗАД", 40, () => ShowPanel(mainPanel), true, 60f);
        UpdateSettingsTexts();
    }

    void BuildControlsCard(RectTransform parent)
    {
        var card = UIFactory.CreateRect("ControlsCard", parent);
        var cardLayout = card.gameObject.AddComponent<LayoutElement>();
        cardLayout.preferredHeight = 390f;
        cardLayout.minHeight = 390f;
        var scroll = card.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        var viewport = UIFactory.CreateRect("ControlsViewport", card);
        UIFactory.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll.viewport = viewport;
        var content = UIFactory.CreateRect("ControlsContent", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, 540f);
        scroll.content = content;

        var title = UIFactory.CreateText(content, "ControlsTitle", "УПРАВЛЕНИЕ", 32, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        title.font = TitleFont;
        UIFactory.Place(title.rectTransform, 0.04f, 0.82f, 0.96f, 0.98f);

        string[,] controls =
        {
            { "БЕГ", "A / D", "← / →", "ЛЕВЫЙ СТИК" },
            { "ПРЫЖОК", "ПРОБЕЛ", "↑", "A" },
            { "РЫВОК", "ЛЕВЫЙ SHIFT", "ПРАВЫЙ SHIFT", "B" },
            { "УДАР", "J", "CTRL / /", "X" }
        };
        string[] headers = { "ДЕЙСТВИЕ", "ИГРОК 1", "ИГРОК 2", "ГЕЙМПАД" };
        for (int c = 0; c < headers.Length; c++)
        {
            var header = UIFactory.CreateText(content, "Header" + c, headers[c], 22, AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            float x0 = c * 0.25f + 0.01f;
            float x1 = (c + 1) * 0.25f - 0.01f;
            UIFactory.Place(header.rectTransform, x0, 0.68f, x1, 0.80f);
        }
        for (int r = 0; r < controls.GetLength(0); r++)
        {
            var row = UIFactory.CreateRect("ControlRow" + r, content);
            UIFactory.Place(row, 0.03f, 0.10f + r * 0.15f, 0.97f, 0.23f + r * 0.15f);
            for (int c = 0; c < 4; c++)
            {
                var cell = UIFactory.CreateText(row, "Cell" + c, controls[r, c], 25, TextColor, TextAnchor.MiddleCenter,
                    c == 0 ? FontStyle.Bold : FontStyle.Normal);
                UIFactory.Place(cell.rectTransform, c * 0.25f + 0.01f, 0f,
                    (c + 1) * 0.25f - 0.01f, 1f);
            }
        }

        var footer = UIFactory.CreateText(content, "ControlsFooter", "Геймпад: левый стик · A — прыжок · B — рывок · X — удар · Esc — пауза", 20,
            SoftColor, TextAnchor.MiddleCenter);
        UIFactory.Place(footer.rectTransform, 0.04f, 0.01f, 0.96f, 0.09f);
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
                row.edit.gameObject.SetActive(false);
                row.del.gameObject.SetActive(false);
                row.nameInput.gameObject.SetActive(false);
            }
            else if (data == null)
            {
                row.info.text = "<size=30><b>СЛОТ " + (i + 1) + "</b></size>\nсохранение повреждено";
                row.cont.gameObject.SetActive(false);
                row.edit.gameObject.SetActive(false);
                row.del.gameObject.SetActive(true);
                row.nameInput.gameObject.SetActive(false);
            }
            else
            {
                row.info.text = FormatSlot(i, data);
                row.cont.gameObject.SetActive(true);
                row.edit.gameObject.SetActive(true);
                row.del.gameObject.SetActive(true);
                row.nameInput.text = string.IsNullOrEmpty(data.displayName) ? "НОВАЯ ИГРА" : data.displayName;
                row.nameInput.gameObject.SetActive(false);
            }

            row.delLabel.text = confirmDeleteSlot == i ? "ТОЧНО?" : "УДАЛИТЬ";
        }
    }

    string FormatSlot(int index, SaveData d)
    {
        var span = System.TimeSpan.FromSeconds(d.playTimeSeconds);
        string time = string.Format("{0:00}:{1:00}:{2:00}", (int)span.TotalHours, span.Minutes, span.Seconds);
        string saved = d.lastSavedUtcTicks == 0 ? "—" : new System.DateTime(d.lastSavedUtcTicks, System.DateTimeKind.Utc)
            .ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        string name = string.IsNullOrEmpty(d.displayName) ? "НОВАЯ ИГРА" : d.displayName;

        return "<size=30><b>" + name + "</b></size>\n" +
               "Время игры " + time + " · Сохранено " + saved;
    }

    static string SanitizeSlotName(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var result = new System.Text.StringBuilder();
        foreach (char c in value)
        {
            bool latin = c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z';
            bool cyrillic = c >= 'А' && c <= 'я' || c == 'Ё' || c == 'ё';
            bool digit = c >= '0' && c <= '9';
            if (latin || cyrillic || digit || c == '_' || c == '-' || c == '!' || c == '(' || c == ')')
                result.Append(c);
            if (result.Length >= SlotNameLimit) break;
        }
        return result.ToString();
    }

    void ToggleSlotNameEdit(int slot)
    {
        var row = rows[slot];
        if (!SaveSystem.Exists(slot)) return;
        bool editing = row.nameInput.gameObject.activeSelf;
        if (editing)
        {
            var data = SaveSystem.Load(slot);
            if (data != null)
            {
                string name = SanitizeSlotName(row.nameInput.text).Trim();
                data.displayName = string.IsNullOrEmpty(name) ? "НОВАЯ ИГРА" : name;
                SaveSystem.Save(data);
            }
            row.nameInput.gameObject.SetActive(false);
            row.info.gameObject.SetActive(true);
            row.editLabel.text = "ИЗМЕНИТЬ";
            RefreshSlots();
        }
        else
        {
            row.info.gameObject.SetActive(false);
            row.nameInput.gameObject.SetActive(true);
            row.nameInput.Select();
            row.nameInput.ActivateInputField();
            row.editLabel.text = "СОХРАНИТЬ";
        }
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
        string name = SanitizeSlotName(newGameNameInput.text).Trim();
        if (!GameSession.NewGame(free, name, out error)) playMessage.text = error;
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
