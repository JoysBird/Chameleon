using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 모바일에서만 한 번 생성되어 씬마다 터치와 뒤로가기를 처리한다.
public sealed class MobileControls : MonoBehaviour
{
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private GameObject settings;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (!Application.isMobilePlatform) return;
        var root = new GameObject(nameof(MobileControls));
        DontDestroyOnLoad(root);
        root.AddComponent<MobileControls>();
        int quality = PlayerPrefs.GetInt("Mobile.Quality", QualitySettings.GetQualityLevel());
        if (quality >= 0 && quality < QualitySettings.names.Length)
            QualitySettings.SetQualityLevel(quality);
        Application.targetFrameRate = PlayerPrefs.GetInt("Mobile.FPS", 60);
    }

    private void OnEnable() => SceneManager.sceneLoaded += PrepareScene;
    private void OnDisable() => SceneManager.sceneLoaded -= PrepareScene;

    // 세로가 좁은 휴대폰과 태블릿 모두에서 기준 UI 영역을 확보한다.
    private void PrepareScene(Scene scene, LoadSceneMode mode)
    {
        settings = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                    scaler.GetComponent<Canvas>().renderMode != RenderMode.WorldSpace)
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                if (node.name == "SettingsPanel") settings = node.gameObject;
        }
    }

    private void Update()
    {
        if (CircleTransition.Busy) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleBack();
            return;
        }

        // 버튼이나 카드 위에서 시작한 터치는 기존 클릭 처리를 그대로 사용한다.
        if (!CardUI.HasSelection || Touchscreen.current == null || EventSystem.current == null) return;
        var touch = Touchscreen.current.primaryTouch;
        if (!touch.press.wasPressedThisFrame || (settings && settings.activeInHierarchy)) return;
        var pointer = new PointerEventData(EventSystem.current) { position = touch.position.ReadValue() };
        EventSystem.current.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            if (hit.gameObject.GetComponentInParent<Selectable>() ||
                hit.gameObject.GetComponentInParent<CardUI>()) return;
        }
        CardUI.CancelSelection();
    }

    // 뒤로가기는 진행 중인 전투를 버리지 않고 가장 위의 UI부터 닫는다.
    private void HandleBack()
    {
        var scene = SceneManager.GetActiveScene().name;
        var dropdown = FindFirstObjectByType<TMPro.TMP_Dropdown>();
        if (dropdown && dropdown.IsExpanded)
        {
            dropdown.Hide();
            return;
        }
        if (scene == "02OptionScene")
        {
            CircleTransition.LoadScene("01MainMenuScene");
            return;
        }
        if (settings && settings.activeSelf)
        {
            settings.SetActive(false);
            return;
        }
        if (CardUI.HasSelection)
        {
            CardUI.CancelSelection();
            return;
        }
        if (scene == "07VictoryScene" || scene == "08DefeatScene")
        {
            Time.timeScale = 1f;
            CircleTransition.LoadScene("01MainMenuScene");
            return;
        }
        if (settings && !(BattleResultManager.Instance && BattleResultManager.Instance.IsBattleEnded))
            settings.SetActive(true);
    }
}
