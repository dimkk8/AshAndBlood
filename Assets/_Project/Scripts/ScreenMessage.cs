using UnityEngine;

// Временное сообщение по центру экрана (потом заменим на нормальный UI)
public class ScreenMessage : MonoBehaviour
{
    static ScreenMessage instance;
    static GUIStyle style;

    string text = "";
    float hideTime;

    public static void Show(string message, float seconds = 3f)
    {
        if (instance == null)
        {
            var go = new GameObject("ScreenMessage");
            instance = go.AddComponent<ScreenMessage>();
        }
        instance.text = message;
        instance.hideTime = Time.time + seconds;
    }

    void OnGUI()
    {
        if (Time.time > hideTime || string.IsNullOrEmpty(text)) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = 32;
        }
        GUI.Label(new Rect(0f, Screen.height * 0.15f, Screen.width, 60f), text, style);
    }
}
