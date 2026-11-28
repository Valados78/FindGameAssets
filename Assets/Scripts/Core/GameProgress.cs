using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class GameSavePaths
{
    public static string DirectoryPath
    {
        get
        {
#if UNITY_EDITOR
            return Path.GetFullPath(Path.Combine(Application.dataPath,"..","UserData","Editor"));
#elif UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
            return Path.Combine(Path.GetDirectoryName(Application.dataPath),"Saves");
#else
            return Path.Combine(Application.persistentDataPath,"Saves");
#endif
        }
    }
}

// IDs survive title/content changes. Access order is defined by GameManager.levels.
public sealed class GameProgress
{
    [Serializable]
    private sealed class Snapshot
    {
        public int version = 1;
        public bool developerMode;
        public List<string> completedLevelIds = new();
    }

    private Snapshot data = new();
    public string FilePath { get; }
    public string BackupPath => FilePath + ".bak";
    public bool DeveloperMode => data.developerMode;
    public string LastError { get; private set; }
    public bool RecoveredFromBackup { get; private set; }

    public GameProgress(string directory)
    {
        FilePath = Path.Combine(Path.GetFullPath(directory),"progress.json");
        if (TryRead(FilePath,out var saved)) data = saved;
        else if (TryRead(BackupPath,out saved))
        {
            data = saved;
            RecoveredFromBackup = true;
        }
        else if (File.Exists(FilePath) || File.Exists(BackupPath))
            LastError = "Файл прогресса повреждён. Начато новое прохождение.";
    }

    public bool IsCompleted(string id) => !string.IsNullOrWhiteSpace(id) && data.completedLevelIds.Contains(id);

    public bool IsUnlocked(int index,IReadOnlyList<LevelData> levels)
    {
        if (index < 0 || index >= levels.Count || levels[index] == null) return false;
        if (DeveloperMode) return true;
        for (int i = 0; i < index; i++)
            if (levels[i] == null || !IsCompleted(levels[i].levelId)) return false;
        return true;
    }

    public bool Complete(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) { LastError = "У уровня отсутствует постоянный ID."; return false; }
        if (IsCompleted(id)) return true;
        var next = Copy();
        next.completedLevelIds.Add(id);
        return Commit(next,false);
    }

    public bool SetDeveloperMode(bool enabled)
    {
        if (DeveloperMode == enabled) return true;
        var next = Copy(); next.developerMode = enabled;
        return Commit(next,false);
    }

    public bool Reset() => Commit(new Snapshot(),true);

    private Snapshot Copy() => new Snapshot
    {
        developerMode = data.developerMode,
        completedLevelIds = new List<string>(data.completedLevelIds)
    };

    private bool Commit(Snapshot next,bool reset)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string json = JsonUtility.ToJson(next,true);
            if (reset)
            {
                // Reset the backup first: it must never resurrect cleared progress.
                WriteAtomic(BackupPath,json,null);
                WriteAtomic(FilePath,json,null);
            }
            else WriteAtomic(FilePath,json,TryRead(FilePath,out _) ? BackupPath : null);
            data = next;
            LastError = null;
            RecoveredFromBackup = false;
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
        {
            LastError = "Не удалось сохранить прогресс. Проверьте доступ к папке игры.";
            Debug.LogWarning("Progress save failed: " + e.Message);
            return false;
        }
    }

    private static void WriteAtomic(string path,string json,string backup)
    {
        string temporary = path + ".tmp";
        using (var stream = new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None))
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(json);
            stream.Write(bytes,0,bytes.Length);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temporary,path,backup);
        else File.Move(temporary,path);
    }

    private static bool TryRead(string path,out Snapshot saved)
    {
        saved = null;
        try
        {
            if (!File.Exists(path)) return false;
            var value = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path));
            if (value == null || value.version != 1) return false;
            value.completedLevelIds ??= new List<string>();
            value.completedLevelIds.RemoveAll(string.IsNullOrWhiteSpace);
            value.completedLevelIds = new List<string>(new HashSet<string>(value.completedLevelIds));
            saved = value;
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is System.Security.SecurityException)
        { return false; }
    }
}
