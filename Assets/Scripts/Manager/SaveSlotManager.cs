using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public struct SaveSlotSummary
{
    public int Slot;
    public bool Exists;
    public bool IsValid;
    public int Level;
    public DateTime LastWriteTime;
    public string Error;
}

public static class SaveSlotManager
{
    public const int SlotCount = 3;

    private const string ActiveSlotPrefsKey = "SaveSlot_Active";
    private static int activeSlot = LoadActiveSlot();

    public static int ActiveSlot => activeSlot;

    public static bool IsValidSlot(int slot)
    {
        return slot >= 1 && slot <= SlotCount;
    }

    public static bool SetActiveSlot(int slot)
    {
        if (!IsValidSlot(slot))
        {
            Debug.LogError($"유효하지 않은 세이브 슬롯입니다: {slot}");
            return false;
        }

        activeSlot = slot;
        PlayerPrefs.SetInt(ActiveSlotPrefsKey, activeSlot);
        PlayerPrefs.Save();
        return true;
    }

    public static string GetGameDataBaseName(int slot)
    {
        ValidateSlot(slot);
        return slot == 1 ? "data" : $"data_{slot}";
    }

    public static string GetGameDataFileName(int slot)
    {
#if UNITY_EDITOR
        return GetGameDataBaseName(slot) + ".json";
#else
        return GetGameDataBaseName(slot) + ".sav";
#endif
    }

    public static string GetGameDataPath(int slot)
    {
        return Path.Combine(Application.persistentDataPath, GetGameDataFileName(slot));
    }

    public static string GetMapFileName(int slot)
    {
        ValidateSlot(slot);
        return slot == 1 ? "mapdata.json" : $"mapdata_{slot}.json";
    }

    public static string GetMapDataPath(int slot)
    {
        return Path.Combine(Application.persistentDataPath, GetMapFileName(slot));
    }

    public static bool SlotExists(int slot)
    {
        RecoverSlot(slot);
        string path = GetGameDataPath(slot);
        return File.Exists(path);
    }

    public static bool TryGetSlotSummary(int slot, out SaveSlotSummary summary)
    {
        summary = new SaveSlotSummary
        {
            Slot = slot,
            IsValid = true,
        };

        if (!IsValidSlot(slot))
        {
            summary.IsValid = false;
            summary.Error = $"Invalid save slot: {slot}";
            return false;
        }

        try
        {
            RecoverSlot(slot);
            string path = GetGameDataPath(slot);
            if (!File.Exists(path)) return true;

            summary.Exists = true;
            summary.LastWriteTime = File.GetLastWriteTime(path);
            string baseName = GetGameDataBaseName(slot);

#if UNITY_EDITOR
            bool loaded = Serializer.TryLoad(baseName, out SaveData saveData, out string error);
#else
            bool loaded = SecureSerializer.TryLoad(baseName, out SaveData saveData, out string error);
#endif
            if (!loaded || saveData == null)
            {
                summary.IsValid = false;
                summary.Error = string.IsNullOrEmpty(error)
                    ? $"Failed to read save slot {slot}."
                    : error;
                return false;
            }

            summary.Level = saveData.saveCurrentLevel;
            return true;
        }
        catch (Exception exception)
        {
            summary.Exists = File.Exists(GetGameDataPath(slot));
            summary.IsValid = false;
            summary.Error = exception.Message;
            Debug.LogWarning($"Failed to read save slot {slot}: {exception.Message}");
            return false;
        }
    }

    public static void RecoverSlot(int slot)
    {
        string gamePath = GetGameDataPath(slot);
        string mapPath = GetMapDataPath(slot);
        SaveFileTransaction.RecoverPair(gamePath, mapPath);
    }

    public static bool AnySlotExists()
    {
        for (int slot = 1; slot <= SlotCount; slot++)
        {
            if (SlotExists(slot)) return true;
        }

        return false;
    }

    public static bool TryDeleteSlot(int slot, out string error)
    {
        error = null;
        if (!IsValidSlot(slot))
        {
            error = $"유효하지 않은 세이브 슬롯입니다: {slot}";
            return false;
        }

        try
        {
            DeleteFileAndBackup(GetGameDataPath(slot));
            DeleteFileAndBackup(GetMapDataPath(slot));
            string markerPath = SaveFileTransaction.GetTransactionMarkerPath(GetGameDataPath(slot));
            if (File.Exists(markerPath)) File.Delete(markerPath);
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            Debug.LogError($"슬롯 {slot} 삭제 실패: {exception}");
            return false;
        }
    }

    private static int LoadActiveSlot()
    {
        int slot = PlayerPrefs.GetInt(ActiveSlotPrefsKey, 1);
        return IsValidSlot(slot) ? slot : 1;
    }

    private static void ValidateSlot(int slot)
    {
        if (!IsValidSlot(slot))
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "세이브 슬롯은 1~3만 사용할 수 있습니다.");
        }
    }

    private static void DeleteFileAndBackup(string path)
    {
        if (File.Exists(path)) File.Delete(path);
        string backupPath = SaveFileTransaction.GetBackupPath(path);
        if (File.Exists(backupPath)) File.Delete(backupPath);
    }
}

public readonly struct PendingSaveFile
{
    public readonly string TempPath;
    public readonly string TargetPath;

    public PendingSaveFile(string tempPath, string targetPath)
    {
        TempPath = tempPath;
        TargetPath = targetPath;
    }
}

public static class SaveFileTransaction
{
    public static string GetBackupPath(string targetPath)
    {
        return targetPath + ".bak";
    }

    public static string GetTransactionMarkerPath(string firstTargetPath)
    {
        return firstTargetPath + ".transaction";
    }

    public static bool TryPrepareText(
        string targetPath,
        string contents,
        Encoding encoding,
        out PendingSaveFile pending,
        out string error)
    {
        pending = default;
        error = null;
        string tempPath = CreateTempPath(targetPath);

        try
        {
            string directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(tempPath, contents, encoding);
            pending = new PendingSaveFile(tempPath, targetPath);
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            TryDelete(tempPath);
            return false;
        }
    }

    public static bool TryCommit(IReadOnlyList<PendingSaveFile> files, out string error)
    {
        error = null;
        if (files == null || files.Count == 0)
        {
            error = "저장할 파일이 없습니다.";
            return false;
        }

        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hadOriginal = new bool[files.Count];
        var installed = new bool[files.Count];
        string markerPath = files.Count > 1 ? GetTransactionMarkerPath(files[0].TargetPath) : null;

        try
        {
            if (markerPath != null)
            {
                File.WriteAllLines(markerPath, GetTargetPaths(files), Encoding.UTF8);
            }

            for (int i = 0; i < files.Count; i++)
            {
                PendingSaveFile file = files[i];
                if (string.IsNullOrEmpty(file.TempPath) || !File.Exists(file.TempPath))
                    throw new IOException($"임시 저장 파일을 찾을 수 없습니다: {file.TempPath}");
                if (!targets.Add(file.TargetPath))
                    throw new IOException($"중복 저장 대상입니다: {file.TargetPath}");

                Recover(file.TargetPath);
                string backupPath = GetBackupPath(file.TargetPath);
                TryDelete(backupPath);
                if (File.Exists(file.TargetPath))
                {
                    File.Move(file.TargetPath, backupPath);
                    hadOriginal[i] = true;
                }
            }

            for (int i = 0; i < files.Count; i++)
            {
                File.Move(files[i].TempPath, files[i].TargetPath);
                installed[i] = true;
            }

            // 마커 삭제가 커밋 지점이다. 이후 남은 .bak은 다음 저장 때 정리해도 안전하다.
            TryDelete(markerPath);
            for (int i = 0; i < files.Count; i++)
            {
                TryDelete(GetBackupPath(files[i].TargetPath));
            }

            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            for (int i = files.Count - 1; i >= 0; i--)
            {
                string targetPath = files[i].TargetPath;
                string backupPath = GetBackupPath(targetPath);
                if (installed[i]) TryDelete(targetPath);

                if (hadOriginal[i] && File.Exists(backupPath))
                {
                    try
                    {
                        File.Move(backupPath, targetPath);
                    }
                    catch (Exception restoreException)
                    {
                        Debug.LogError($"세이브 백업 복원 실패: {restoreException}");
                    }
                }

                TryDelete(files[i].TempPath);
            }

            TryDelete(markerPath);

            return false;
        }
    }

    public static void Recover(string targetPath)
    {
        string backupPath = GetBackupPath(targetPath);
        if (!File.Exists(targetPath) && File.Exists(backupPath))
        {
            File.Move(backupPath, targetPath);
        }
    }

    public static void RecoverPair(string firstTargetPath, string secondTargetPath)
    {
        string markerPath = GetTransactionMarkerPath(firstTargetPath);
        if (!File.Exists(markerPath))
        {
            Recover(firstTargetPath);
            Recover(secondTargetPath);
            return;
        }

        RestoreOrRemoveIncompleteTarget(firstTargetPath);
        RestoreOrRemoveIncompleteTarget(secondTargetPath);
        TryDelete(markerPath);
    }

    public static void Discard(PendingSaveFile pending)
    {
        TryDelete(pending.TempPath);
    }

    private static string CreateTempPath(string targetPath)
    {
        return targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
    }

    private static string[] GetTargetPaths(IReadOnlyList<PendingSaveFile> files)
    {
        var paths = new string[files.Count];
        for (int i = 0; i < files.Count; i++) paths[i] = files[i].TargetPath;
        return paths;
    }

    private static void RestoreOrRemoveIncompleteTarget(string targetPath)
    {
        string backupPath = GetBackupPath(targetPath);
        if (File.Exists(backupPath))
        {
            TryDelete(targetPath);
            File.Move(backupPath, targetPath);
        }
        else
        {
            TryDelete(targetPath);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"임시 세이브 파일 정리 실패: {exception.Message}");
        }
    }
}
