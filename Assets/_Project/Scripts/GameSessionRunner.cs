using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Работает в игровой сцене: расставляет игроков по сохранению и сохраняет прогресс
public class GameSessionRunner : MonoBehaviour
{
    const float AutosaveInterval = 15f;

    float timer;
    bool lastDash;

    void Start()
    {
        if (!GameSession.Active) return;

        if (GameSession.RestorePending)
        {
            Restore();
            GameSession.RestorePending = false;
        }

        lastDash = GameProgress.DashUnlocked;
        SaveNow();
    }

    void Update()
    {
        if (!GameSession.Active) return;

        GameSession.Data.playTimeSeconds += Time.deltaTime;
        timer += Time.unscaledDeltaTime;

        bool dashChanged = GameProgress.DashUnlocked != lastDash;
        if (timer >= AutosaveInterval || dashChanged)
        {
            lastDash = GameProgress.DashUnlocked;
            SaveNow();
        }
    }

    void OnApplicationQuit()
    {
        SaveNow();
    }

    void Restore()
    {
        foreach (var state in GameSession.Data.players)
        {
            var go = GameObject.Find(state.name);
            if (go == null) continue;

            Vector3 pos = new Vector3(state.x, state.y, 0f);
            var health = go.GetComponent<Health>();
            if (health != null) health.TeleportTo(pos);
            else go.transform.position = pos;
        }

        var cam = FindFirstObjectByType<CameraController>();
        if (cam != null) cam.SnapNow();
    }

    public void SaveNow()
    {
        if (!GameSession.Active) return;
        timer = 0f;

        var data = GameSession.Data;
        data.sceneName = SceneManager.GetActiveScene().name;
        data.dashUnlocked = GameProgress.DashUnlocked;
        data.lastSavedUtcTicks = DateTime.UtcNow.Ticks;

        data.players.Clear();
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h.team != Team.Player) continue;
            Vector3 p = h.RespawnPosition;
            data.players.Add(new PlayerSaveState { name = h.gameObject.name, x = p.x, y = p.y });
        }

        SaveSystem.Save(data);
    }
}
