using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 기존 DataBase.SaveToJson / LoadFromJson 이 고정으로 사용하는 "data" 키를 유지하면서
/// 추가 세이브 슬롯을 별도 파일로 보관하기 위한 호환 레이어.
///
/// 슬롯 0은 기존 배포 세이브와의 호환을 위해 legacy 파일명(data, mapdata)을 계속 사용한다.
/// 슬롯 1 이상은 data_slot_N / mapdata_slot_N 파일군으로 분리한다.
/// </summary>
public static class SaveSlotManager
{
    public const int LegacySlot = 0;
    public const int DefaultMaxSlotCount = 3;

    private const string CurrentSlotKey = "SaveSlot_Current";
    private const string RuntimeMapKey = "MapData_Runtime";
    private const string LegacyDataStem = "data";
    private const string LegacyMapStem = "mapdata";

    private static readonly string[] KnownExtensions =
    {
        string.Empty,
        ".json",
        ".dat",
        ".bytes",
        ".save"
    };

    public static int CurrentSlot => Mathf.Max(LegacySlot, PlayerPrefs.GetInt(CurrentSlotKey, LegacySlot));

    public static void SetCurrentSlot(int slot)
    {
        slot = NormalizeSlot(slot);

        EnsureLegacySlotSnapshot();
        StoreRuntimeMapForSlot(CurrentSlot);
        RestoreRuntimeMapForSlot(slot);

        PlayerPrefs.SetInt(CurrentSlotKey, slot);
        PlayerPrefs.Save();
    }

    public static bool HasSave(int slot)
    {
        slot = NormalizeSlot(slot);

        if (slot == LegacySlot)
            return HasAnyFileVariant(LegacyDataStem) || HasAnyFileVariant(GetSlotDataStem(LegacySlot));

        return HasAnyFileVariant(GetSlotDataStem(slot));
    }

    public static bool SaveCurrentSlot()
    {
        int slot = CurrentSlot;

        EnsureLegacySlotSnapshot();
        RestoreRuntimeMapForSlot(slot);

        DataBase.Instance.SaveToJson();

        CopyLegacyFilesToSlot(slot);
        StoreRuntimeMapForSlot(slot);

        // 슬롯 1 이상 저장 후에도 기존 배포 세이브 파일(data/mapdata)은 슬롯 0 내용으로 되돌린다.
        // 이렇게 해야 슬롯 기능을 사용한 뒤에도 구버전/기존 코드가 legacy 세이브를 읽을 때 훼손되지 않는다.
        if (slot != LegacySlot)
            RestoreLegacyFilesFromSlot(LegacySlot);

        return true;
    }

    public static bool LoadCurrentSlot()
    {
        int slot = CurrentSlot;

        if (!HasSave(slot))
        {
            Debug.LogWarning($"세이브 슬롯 {slot}에 저장 데이터가 없습니다.");
            return false;
        }

        EnsureLegacySlotSnapshot();
        StoreRuntimeMapForSlot(CurrentSlot);

        if (slot == LegacySlot)
        {
            RestoreLegacyFilesFromSlot(LegacySlot);
        }
        else
        {
            RestoreLegacyFilesFromSlot(slot);
        }

        RestoreRuntimeMapForSlot(slot);

        DataBase.Instance.LoadFromJson();

        StoreRuntimeMapForSlot(slot);

        // 로드용으로 잠시 덮어쓴 legacy 파일을 다시 슬롯 0 내용으로 복구한다.
        if (slot != LegacySlot)
            RestoreLegacyFilesFromSlot(LegacySlot);

        return true;
    }

    public static void DeleteSlot(int slot)
    {
        slot = NormalizeSlot(slot);

        DeleteFileVariants(GetSlotDataStem(slot));
        DeleteFileVariants(GetSlotMapStem(slot));
        PlayerPrefs.DeleteKey(GetRuntimeMapKeyForSlot(slot));

        if (slot == LegacySlot)
        {
            DeleteFileVariants(LegacyDataStem);
            DeleteFileVariants(LegacyMapStem);
            PlayerPrefs.DeleteKey(RuntimeMapKey);
        }

        if (CurrentSlot == slot)
            PlayerPrefs.SetInt(CurrentSlotKey, LegacySlot);

        PlayerPrefs.Save();
    }

    private static int NormalizeSlot(int slot)
    {
        return Mathf.Max(LegacySlot, slot);
    }

    private static void EnsureLegacySlotSnapshot()
    {
        if (!HasAnyFileVariant(GetSlotDataStem(LegacySlot)) && HasAnyFileVariant(LegacyDataStem))
            CopyFileVariants(LegacyDataStem, GetSlotDataStem(LegacySlot));

        if (!HasAnyFileVariant(GetSlotMapStem(LegacySlot)) && HasAnyFileVariant(LegacyMapStem))
            CopyFileVariants(LegacyMapStem, GetSlotMapStem(LegacySlot));

        if (!PlayerPrefs.HasKey(GetRuntimeMapKeyForSlot(LegacySlot)) && PlayerPrefs.HasKey(RuntimeMapKey))
            PlayerPrefs.SetString(GetRuntimeMapKeyForSlot(LegacySlot), PlayerPrefs.GetString(RuntimeMapKey));
    }

    private static void CopyLegacyFilesToSlot(int slot)
    {
        CopyFileVariants(LegacyDataStem, GetSlotDataStem(slot));
        CopyFileVariants(LegacyMapStem, GetSlotMapStem(slot));
    }

    private static void RestoreLegacyFilesFromSlot(int slot)
    {
        CopyFileVariants(GetSlotDataStem(slot), LegacyDataStem);
        CopyFileVariants(GetSlotMapStem(slot), LegacyMapStem);
    }

    private static void StoreRuntimeMapForSlot(int slot)
    {
        if (!PlayerPrefs.HasKey(RuntimeMapKey))
            return;

        PlayerPrefs.SetString(GetRuntimeMapKeyForSlot(slot), PlayerPrefs.GetString(RuntimeMapKey));
    }

    private static void RestoreRuntimeMapForSlot(int slot)
    {
        string slotKey = GetRuntimeMapKeyForSlot(slot);

        if (PlayerPrefs.HasKey(slotKey))
        {
            PlayerPrefs.SetString(RuntimeMapKey, PlayerPrefs.GetString(slotKey));
        }
        else if (slot != LegacySlot)
        {
            PlayerPrefs.DeleteKey(RuntimeMapKey);
        }
    }

    private static string GetSlotDataStem(int slot)
    {
        return $"data_slot_{slot}";
    }

    private static string GetSlotMapStem(int slot)
    {
        return $"mapdata_slot_{slot}";
    }

    private static string GetRuntimeMapKeyForSlot(int slot)
    {
        return $"MapData_Runtime_Slot_{slot}";
    }

    private static bool HasAnyFileVariant(string stem)
    {
        foreach (string extension in KnownExtensions)
        {
            if (File.Exists(GetPath(stem, extension)))
                return true;
        }

        return false;
    }

    private static void CopyFileVariants(string sourceStem, string targetStem)
    {
        foreach (string extension in KnownExtensions)
        {
            string sourcePath = GetPath(sourceStem, extension);
            if (!File.Exists(sourcePath))
                continue;

            string targetPath = GetPath(targetStem, extension);
            File.Copy(sourcePath, targetPath, true);
        }
    }

    private static void DeleteFileVariants(string stem)
    {
        foreach (string extension in KnownExtensions)
        {
            string path = GetPath(stem, extension);
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static string GetPath(string stem, string extension)
    {
        return Path.Combine(Application.persistentDataPath, stem + extension);
    }
}
