using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DataLogger : MonoBehaviour
{
    private const string CalibrationScenePath = "Assets/Project/Scenes/Start Scenes/Start Group 1.unity";
    private const string CsvHeader = "ParticipantID,SceneName,Direction,DurationSeconds,RecordedAt,StudyGroup\n";

    public static DataLogger Instance { get; private set; }

    private string _csvFilePath;
    private string _participantId;
    private string _studyGroup;
    private string _currentSceneName;
    private float _sceneStartTime;

    public static bool TryBeginStudy(int group)
    {
        if (Instance == null)
            new GameObject(nameof(DataLogger)).AddComponent<DataLogger>();

        return Instance.BeginSession(((char)('A' + group - 1)).ToString());
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        bool isCalibrationScene = gameObject.scene.path == CalibrationScenePath;
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (isCalibrationScene) BeginSession("A");
    }

    private void OnEnable()
    {
        if (Instance == this) SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private bool BeginSession(string group)
    {
        EndSession();
        var participantId = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture)
                            + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        var directory = Application.persistentDataPath;
        var csvPath = Path.Combine(directory, $"participant_{participantId}.csv");

        try
        {
            Directory.CreateDirectory(directory);
            using (var stream = new FileStream(csvPath, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, Encoding.UTF8))
                writer.Write(CsvHeader);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogError($"[DataLogger] Could not create the session CSV: {error.Message}");
            return false;
        }

        _participantId = participantId;
        _studyGroup = group;
        _csvFilePath = csvPath;
        Debug.Log($"[DataLogger] Saving data to: {_csvFilePath}");
        return true;
    }

    public void EndSession()
    {
        _csvFilePath = null;
        _currentSceneName = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path == SceneBucketManager.StudyStartPath)
        {
            EndSession();
            return;
        }

        _currentSceneName = scene.name;
        _sceneStartTime = Time.unscaledTime;
    }

    public void LogChoice(string direction)
    {
        if (_csvFilePath == null || _currentSceneName == null) return;

        float duration = Time.unscaledTime - _sceneStartTime;
        string sceneName = "\"" + _currentSceneName.Replace("\"", "\"\"") + "\"";
        string line = FormattableString.Invariant(
            $"{_participantId},{sceneName},{direction},{duration:F2},{DateTimeOffset.Now:O},{_studyGroup}\n");

        try
        {
            File.AppendAllText(_csvFilePath, line, Encoding.UTF8);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogError($"[DataLogger] Could not save the choice to '{_csvFilePath}': {error.Message}");
        }
    }
}
