using System;
using System.IO;
using System.Text;
using UnityEngine;

public class Serializer
{
    public static T Load<T>(string filename) where T : class
    {
        if (TryLoad(filename, out T data, out string error)) return data;
        if (!string.IsNullOrEmpty(error)) Debug.LogWarning(error);
        return default;
    }

    public static void Save<T>(string filename, T data) where T : class
    {
        if (!TrySave(filename, data, out string error))
        {
            throw new IOException(error);
        }
    }

    public static bool TryLoad<T>(string filename, out T data, out string error) where T : class
    {
        data = default;
        error = null;
        string filePath = Path.Combine(Application.persistentDataPath, filename + ".json");
        SaveFileTransaction.Recover(filePath);

        if (!File.Exists(filePath))
        {
            error = $"세이브 파일을 찾을 수 없습니다: {filePath}";
            return false;
        }

        try
        {
            string jsonData = File.ReadAllText(filePath, Encoding.UTF8);
            data = JsonUtility.FromJson<T>(jsonData);
            if (data == null)
            {
                error = $"세이브 데이터를 해석할 수 없습니다: {filePath}";
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    public static bool TrySave<T>(string filename, T data, out string error) where T : class
    {
        if (!TryPrepareSave(filename, data, out PendingSaveFile pending, out error)) return false;
        return SaveFileTransaction.TryCommit(new[] { pending }, out error);
    }

    public static bool TryPrepareSave<T>(
        string filename,
        T data,
        out PendingSaveFile pending,
        out string error) where T : class
    {
        string filePath = Path.Combine(Application.persistentDataPath, filename + ".json");
        string json = JsonUtility.ToJson(data);
        return SaveFileTransaction.TryPrepareText(filePath, json, Encoding.UTF8, out pending, out error);
    }
}
