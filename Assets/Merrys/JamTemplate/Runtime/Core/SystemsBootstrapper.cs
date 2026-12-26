using UnityEngine;

namespace JamTemplate.Core
{
    /// <summary>
    /// ゲーム起動時に、全シーン共通のSystemsプレハブ（シーン遷移とフェード）を1つだけ作る。
    /// どのシーンから再生しても動くようにするため、シーンには置かずに起動時に自動で作る。
    /// </summary>
    public static class SystemsBootstrapper
    {
        private const string SYSTEMS_PREFAB_PATH = "Systems";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateSystems()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName == "AudioPreview" || sceneName == "AudioPreviewNext" || SceneLoader.Instance != null)
            {
                return;
            }

            var prefab = Resources.Load<GameObject>(SYSTEMS_PREFAB_PATH);
            if (prefab == null)
            {
                Debug.LogError("[SystemsBootstrapper] Systemsプレハブが見つかりません。メニューの Jam > Setup Template を実行してください。");
                return;
            }

            GameObject systems = Object.Instantiate(prefab);
            systems.name = prefab.name;
            Object.DontDestroyOnLoad(systems);
        }
    }
}

