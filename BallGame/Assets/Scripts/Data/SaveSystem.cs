using System;
using System.IO;
using UnityEngine;

public static class SaveSystem
{
    private static string SavePath =>
        Path.Combine(
            Application.persistentDataPath,
            "save.json"
        );

    public static bool HasSave =>
        File.Exists(SavePath);

    public static string FilePath => SavePath;

    public static bool Save(SaveData data)
    {
        string tempPath = SavePath + ".tmp";

        try
        {
            Directory.CreateDirectory(
                Application.persistentDataPath
            );

            string json =
                JsonUtility.ToJson(data, true);

            File.WriteAllText(tempPath, json);

            if (File.Exists(SavePath))
            {
                File.Replace(
                    tempPath,
                    SavePath,
                    null
                );
            }
            else
            {
                File.Move(tempPath, SavePath);
            }

            Debug.Log(
                $"저장 완료\n{SavePath}"
            );

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"저장 실패: {e.Message}"
            );

            return false;
        }
    }

    public static bool TryLoad(out SaveData data)
    {
        data = null;

        if (!HasSave)
            return false;

        try
        {
            string json =
                File.ReadAllText(SavePath);

            data =
                JsonUtility.FromJson<SaveData>(json);

            if (data == null)
            {
                throw new Exception(
                    "저장 데이터가 비어 있습니다."
                );
            }

            if (data.version != 1)
            {
                throw new Exception(
                    "지원하지 않는 저장 파일 버전입니다."
                );
            }

            if (string.IsNullOrWhiteSpace(
                data.sceneName))
            {
                throw new Exception(
                    "저장된 스테이지 정보가 없습니다."
                );
            }

            Debug.Log(
                $"불러오기 완료: {data.sceneName}"
            );

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"불러오기 실패: {e.Message}"
            );

            data = null;

            return false;
        }
    }

    public static bool DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }

            if (File.Exists(SavePath + ".tmp"))
            {
                File.Delete(SavePath + ".tmp");
            }

            Debug.Log("저장 파일 삭제 완료");

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"저장 파일 삭제 실패: {e.Message}"
            );

            return false;
        }
    }
}