using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class PlayerSaveState
{
    public string name;
    public float x;
    public float y;
}

// Содержимое одного слота сохранения
[Serializable]
public class SaveData
{
    public int version = 1;
    public int slot;
    public string displayName = "";
    [Tooltip("Внутренний код сессии для сетевой логики и разработки")]
    public string sessionId = "";
    public string sceneName = "";
    public float playTimeSeconds;
    public long lastSavedUtcTicks;
    public bool dashUnlocked;
    public List<PlayerSaveState> players = new List<PlayerSaveState>();
}

// Чтение и запись слотов на диск (JSON в папке Application.persistentDataPath/saves)
public static class SaveSystem
{
    public const int SlotCount = 3;

    static string Folder
    {
        get { return Path.Combine(Application.persistentDataPath, "saves"); }
    }

    public static string PathFor(int slot)
    {
        return Path.Combine(Folder, "slot_" + (slot + 1) + ".json");
    }

    public static bool Exists(int slot)
    {
        return File.Exists(PathFor(slot));
    }

    // Возвращает null, если файла нет или он повреждён
    public static SaveData Load(int slot)
    {
        try
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data != null) data.slot = slot;
            return data;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Не удалось прочитать слот " + (slot + 1) + ": " + e.Message);
            return null;
        }
    }

    public static bool Save(SaveData data)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            string path = PathFor(data.slot);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Не удалось сохранить слот " + (data.slot + 1) + ": " + e.Message);
            return false;
        }
    }

    public static void Delete(int slot)
    {
        try
        {
            string path = PathFor(slot);
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Не удалось удалить слот " + (slot + 1) + ": " + e.Message);
        }
    }

    // Код из 6 символов без похожих букв и цифр (без 0/O, 1/I)
    public static string NewSessionId()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rng = new System.Random(Guid.NewGuid().GetHashCode());
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 6; i++) sb.Append(chars[rng.Next(chars.Length)]);
        return sb.ToString();
    }
}
