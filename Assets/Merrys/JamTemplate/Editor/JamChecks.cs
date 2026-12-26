using System.Collections.Generic;
using System.IO;
using System.Linq;
using JamTemplate.Core;
using JamTemplate.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yamamoto.AudioTools;

/// <summary>保存済みのテンプレート構成とシーンの参照を検査する。</summary>
/// <remarks>接続: Jamメニューまたはバッチの -executeMethod JamChecks.Validate で呼ぶ。</remarks>
public sealed class JamChecks : IPreprocessBuildWithReport, IProcessSceneWithReport
{
    /// <summary>通常のビルド処理より前に検査する。</summary>
    public int callbackOrder => -100;

    /// <summary>保存済みのシーンをプレビューで検査し、編集中のシーン構成を維持する。</summary>
    [MenuItem("Jam/Validate Template")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new BuildFailedException("[JamChecks] Playモードを終了してから検査してください。");
        }

        string[] paths = ValidateProject();
        foreach (string path in paths)
        {
            Scene loaded = SceneManager.GetSceneByPath(path);
            if (loaded.IsValid() && loaded.isDirty)
            {
                throw new BuildFailedException($"[JamChecks] 未保存の変更があります。保存後に再実行してください。{path}");
            }

            Scene preview = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                ValidateScene(preview);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        Debug.Log($"[JamChecks] 保存済みシーン{paths.Length}件とSystemsの検査に合格しました。");
    }

    /// <summary>Windows x64向けのMono版をプロジェクト内のBuildsへ出力する。</summary>
    /// <remarks>接続: -buildTarget Win64 -executeMethod JamChecks.BuildWindows で呼ぶ。</remarks>
    [MenuItem("Jam/Build Windows")]
    public static void BuildWindows()
    {
        Validate();
        NamedBuildTarget target = NamedBuildTarget.Standalone;
        if (PlayerSettings.GetScriptingBackend(target) != ScriptingImplementation.Mono2x)
        {
            throw new BuildFailedException("[JamChecks] StandaloneのScripting BackendをMonoに設定してください。");
        }

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
        if (!Application.isBatchMode)
        {
            folder = Path.Combine(folder, System.DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            if (Directory.Exists(folder)) { throw new BuildFailedException("[JamChecks] Output already exists."); }
        }
        Directory.CreateDirectory(folder);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EnabledScenes(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = Path.Combine(folder, "Jam.exe"),
            options = BuildOptions.StrictMode
        });

        if (report == null || report.summary.result != BuildResult.Succeeded)
        {
            throw new BuildFailedException("[JamChecks] Windowsビルドに失敗しました。直前のエラーを確認してください。");
        }
        Debug.Log($"[JamChecks] Windowsビルド成功 {report.summary.outputPath}");
    }

    /// <summary>通常のビルドでも開始前にシーン登録とSystemsを検査する。</summary>
    public void OnPreprocessBuild(BuildReport report)
    {
        ValidateProject();
    }

    /// <summary>ビルド中はUnityが開いたシーンをそのまま検査する。</summary>
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report != null)
        {
            ValidateScene(scene);
        }
    }

    #region 設定値
    private const string SCENES = "Assets/_Project/Scenes/";
    private const string SYSTEMS = "Assets/_Project/Resources/Systems.prefab";
    #endregion

    #region 内部処理
    private static string[] EnabledScenes()
    {
        return EditorBuildSettings.scenes.Where(entry => entry.enabled).Select(entry => entry.path).ToArray();
    }

    private static string[] ValidateProject()
    {
        string[] paths = EnabledScenes();
        foreach (string name in new[] { SceneNames.Title, SceneNames.Game, SceneNames.Result })
        {
            string path = SCENES + name + ".unity";
            if (!paths.Contains(path) || paths.Count(item => Path.GetFileNameWithoutExtension(item) == name) != 1)
            {
                throw new BuildFailedException($"[JamChecks] Build Settingsに重複なく有効なシーンを登録してください。{path}");
            }
        }
        if (paths[0] != SCENES + SceneNames.Title + ".unity")
        {
            throw new BuildFailedException("[JamChecks] Build Settingsの先頭の有効なシーンをTitleにしてください。");
        }
        foreach (string path in paths)
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            {
                throw new BuildFailedException($"[JamChecks] シーンが見つかりません。{path}");
            }
        }
        GameObject systems = AssetDatabase.LoadAssetAtPath<GameObject>(SYSTEMS);
        if (!systems || !systems.GetComponent<SceneLoader>() || !systems.GetComponent<JamTemplate.Core.InputManager>() || !systems.GetComponent<JamTemplate.Audio.PlayerAudioSettings>())
        {
            throw new BuildFailedException($"[JamChecks] Systems、PlayerAudioSettings、InputManagerまたはSceneLoaderがありません。{SYSTEMS}");
        }
        ValidateRoot(systems, SYSTEMS);
        return paths;
    }

    private static void Require<T>(IEnumerable<GameObject> roots, string path) where T : Component
    {
        if (!roots.Any(root => root.GetComponentInChildren<T>(true)))
        {
            throw new BuildFailedException($"[JamChecks] {path} に {typeof(T).Name} がありません。");
        }
    }

    private static void ValidateScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            ValidateRoot(root, scene.path);
        }

        if (scene.name != SceneNames.Title && scene.name != SceneNames.Game && scene.name != SceneNames.Result)
        {
            return;
        }
        Require<Camera>(roots, scene.path);
        Require<AudioListener>(roots, scene.path);
        Require<EventSystem>(roots, scene.path);
        Require<SceneButtons>(roots, scene.path);
        Require<GroupAudioPlayer>(roots, scene.path);
        if (scene.name == SceneNames.Title || scene.name == SceneNames.Game)
            Require<JamTemplate.UI.AudioSettingsPanel>(roots, scene.path);
        if (scene.name == SceneNames.Game)
        {
            var managers = roots.SelectMany(root => root.GetComponentsInChildren<GameManager>(true)).ToArray();
            var pauses = roots.SelectMany(root => root.GetComponentsInChildren<PauseInput>(true)).ToArray();
            if (managers.Length != 1 || !IsConfiguredActive(managers[0]) ||
                pauses.Length != 1 || !IsConfiguredActive(pauses[0]))
                throw new BuildFailedException("[JamChecks] GameManagerとPauseInputは各1件だけ配置し、有効にしてください。");
            var pause = new SerializedObject(pauses[0]);
            var resume = pause.FindProperty("_resumeButton").objectReferenceValue as GameObject;
            var button = resume ? resume.GetComponent<Button>() : null;
            if (pause.FindProperty("_gameManager").objectReferenceValue != managers[0] || !button ||
                !Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(i =>
                    button.onClick.GetPersistentTarget(i) == managers[0] &&
                    button.onClick.GetPersistentMethodName(i) == nameof(GameManager.Resume)))
                throw new BuildFailedException("[JamChecks] PauseInputとRESUMEを同じGameManagerに接続してください。");
        }
        if (scene.name == SceneNames.Result)
        {
            Require<ResultView>(roots, scene.path);
        }
    }

    // プレビューでも保存された親階層の有効状態を調べる。
    private static bool IsConfiguredActive(Behaviour component)
    {
        for (var node = component.transform; node; node = node.parent)
            if (!node.gameObject.activeSelf) return false;
        return component.enabled;
    }

    private static void ValidateRoot(GameObject root, string path)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            string location = $"{path} / {child.name}";
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
            {
                throw new BuildFailedException($"[JamChecks] Missing Script {location}");
            }

            foreach (MonoBehaviour component in child.GetComponents<MonoBehaviour>())
            {
                if (!component)
                {
                    continue;
                }
                ValidateReferences(component, location + " / " + component.GetType().Name);
            }
        }
    }

    private static void ValidateReferences(MonoBehaviour component, string location)
    {
        using var data = new SerializedObject(component);
        using SerializedProperty iterator = data.GetIterator();
        // SerializeReference の循環を再帰的にたどらない。
        bool enterChildren = true;
        while (iterator.Next(enterChildren))
        {
            enterChildren = iterator.propertyType == SerializedPropertyType.Generic;
            if (iterator.propertyType == SerializedPropertyType.ObjectReference &&
                !iterator.objectReferenceValue && iterator.objectReferenceInstanceIDValue != 0)
            {
                throw new BuildFailedException($"[JamChecks] 参照切れ {location}.{iterator.propertyPath}");
            }
        }

        void RequireField(string name)
        {
            if (data.FindProperty(name)?.objectReferenceValue == null)
            {
                throw new BuildFailedException($"[JamChecks] 必須参照が未設定です。{location}.{name}");
            }
        }

        switch (component)
        {
            case JamTemplate.Audio.PlayerAudioSettings _:
                RequireField("_mixer");
                break;
            case JamTemplate.UI.AudioSettingsPanel _:
                RequireField("_menu");
                RequireField("_master");
                RequireField("_bgm");
                RequireField("_se");
                RequireField("_masterText");
                RequireField("_bgmText");
                RequireField("_seText");
                break;
            case JamTemplate.Core.InputManager _:
                RequireField("_controls");
                var controls = data.FindProperty("_controls").objectReferenceValue as UnityEngine.InputSystem.InputActionAsset;
                foreach (string key in new[] { "Common/Pause", "Common/Confirm", "Common/Cancel" })
                {
                    if (!controls || controls.FindAction(key) == null)
                    {
                        throw new BuildFailedException("[JamChecks] Missing " + key);
                    }
                }
                SerializedProperty players = data.FindProperty("_players");
                for (int i = 0; i < players.arraySize; i++)
                {
                    if (!players.GetArrayElementAtIndex(i).objectReferenceValue)
                    {
                        throw new BuildFailedException($"[JamChecks] Players[{i}] is empty.");
                    }
                }
                break;
            case SceneLoader _:
                RequireField("_fadeGroup");
                break;
            case GameManager _:
                if (data.FindProperty("_useTimer")?.boolValue == true)
                {
                    RequireField("_timer");
                }
                break;
            case PauseInput _:
                RequireField("_gameManager");
                RequireField("_pausePanel");
                RequireField("_resumeButton");
                break;
            case ResultView _:
                RequireField("_resultLabel");
                break;
            case ScoreView _:
                RequireField("_label");
                break;
            case GroupAudioPlayer _:
                RequireField("_bgmOutput");
                RequireField("_seOutput");
                if (data.FindProperty("_bgmOutput").objectReferenceValue == data.FindProperty("_seOutput").objectReferenceValue)
                {
                    throw new BuildFailedException($"[JamChecks] BGMとSEに別々の出力先が必要です。{location}");
                }
                break;
            case Button button:
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    if (!button.onClick.GetPersistentTarget(i) || string.IsNullOrEmpty(button.onClick.GetPersistentMethodName(i)))
                    {
                        throw new BuildFailedException($"[JamChecks] ボタン接続が不完全です。{location} #{i}");
                    }
                }
                break;
        }
    }
    #endregion
}
