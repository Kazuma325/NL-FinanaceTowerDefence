using System.IO;
using UnityEngine;

public class SaveLoadManager
{
    public const int SlotCount = 3;

    private string GetFilePath(int slotIndex)
    {
        return Path.Combine(Application.persistentDataPath, $"save_slot_{slotIndex}.json");
    }

    public bool HasSaveData(int slotIndex)
    {
        if (!IsValidSlot(slotIndex)) return false;
        return File.Exists(GetFilePath(slotIndex));
    }

    public bool Save(int slotIndex, GameState state)
    {
        if (!IsValidSlot(slotIndex) || state == null) return false;

        string json = JsonUtility.ToJson(state, true);
        File.WriteAllText(GetFilePath(slotIndex), json);
        return true;
    }

    public GameState Load(int slotIndex)
    {
        if (!HasSaveData(slotIndex)) return null;

        string json = File.ReadAllText(GetFilePath(slotIndex));
        return JsonUtility.FromJson<GameState>(json);
    }

    public bool Delete(int slotIndex)
    {
        if (!HasSaveData(slotIndex)) return false;

        File.Delete(GetFilePath(slotIndex));
        return true;
    }

    private bool IsValidSlot(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < SlotCount;
    }
}