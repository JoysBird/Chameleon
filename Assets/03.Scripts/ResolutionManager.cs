using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResolutionManager : MonoBehaviour
{
    // 옵션 씬에 있는 전체화면과 창모드 토글을 연결한다.
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle windowedToggle;

    // 해상도 목록의 순서는 드롭다운의 항목 순서와 같다.
    private readonly Vector2Int[] resolutions =
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720)
    };

    private Vector2Int selectedSize;
    private FullScreenMode selectedMode;

    // 설정을 열 때 현재 화면 상태를 표시하고 토글 입력을 연결한다.
    private void OnEnable()
    {
        if (Application.isMobilePlatform)
        {
            SetupMobile();
            return;
        }
        selectedSize = new Vector2Int(Screen.width, Screen.height);
        selectedMode = Screen.fullScreenMode;
        int index = System.Array.IndexOf(resolutions, selectedSize);
        if (index >= 0 && TryGetComponent(out TMP_Dropdown dropdown))
            dropdown.SetValueWithoutNotify(index);

        if (fullscreenToggle != null && windowedToggle != null)
        {
            bool fullscreen = selectedMode != FullScreenMode.Windowed;
            Toggle activeToggle = fullscreen ? fullscreenToggle : windowedToggle;
            activeToggle.SetIsOnWithoutNotify(true);
            fullscreenToggle.onValueChanged.AddListener(SelectFullscreen);
            windowedToggle.onValueChanged.AddListener(SelectWindowed);
        }
    }

    // 설정을 다시 열었을 때 같은 클릭이 두 번 처리되지 않게 한다.
    private void OnDisable()
    {
        if (Application.isMobilePlatform)
        {
            if (fullscreenToggle) fullscreenToggle.onValueChanged.RemoveListener(SetFastMode);
            if (windowedToggle) windowedToggle.onValueChanged.RemoveListener(SetVibration);
            return;
        }
        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.RemoveListener(SelectFullscreen);
        if (windowedToggle != null)
            windowedToggle.onValueChanged.RemoveListener(SelectWindowed);
    }

    // 기존 드롭다운 연결을 통해 선택한 해상도를 적용한다.
    public void ChangeResolution(int index)
    {
        if (Application.isMobilePlatform)
        {
            if (index < 0 || index >= QualitySettings.names.Length) return;
            QualitySettings.SetQualityLevel(index);
            PlayerPrefs.SetInt("Mobile.Quality", index);
            PlayerPrefs.Save();
            return;
        }
        if (index < 0 || index >= resolutions.Length)
            return;

        selectedSize = resolutions[index];
        ApplyDisplaySettings();
    }

    // 전체화면 체크가 켜지면 Windows 전용 전체화면을 요청한다.
    private void SelectFullscreen(bool isOn)
    {
        if (!isOn)
            return;

        selectedMode = FullScreenMode.ExclusiveFullScreen;
        ApplyDisplaySettings();
    }

    // 창모드 체크가 켜지면 선택한 해상도의 일반 창으로 전환한다.
    private void SelectWindowed(bool isOn)
    {
        if (!isOn)
            return;

        selectedMode = FullScreenMode.Windowed;
        ApplyDisplaySettings();
    }

    // 해상도와 화면 모드를 함께 적용한다.
    private void ApplyDisplaySettings()
    {
        Screen.SetResolution(selectedSize.x, selectedSize.y, selectedMode);
    }

    // 모바일에서는 같은 패널을 그래픽 품질, 프레임, 진동 설정으로 사용한다.
    private void SetupMobile()
    {
        var title = transform.parent.Find("VideoTitle");
        if (title && title.TryGetComponent(out TMP_Text label)) label.text = WarriorLanguage.Local("Quality");
        if (TryGetComponent(out TMP_Dropdown dropdown))
        {
            dropdown.ClearOptions();
            dropdown.AddOptions(new System.Collections.Generic.List<string>(System.Array.ConvertAll(QualitySettings.names, WarriorLanguage.Local)));
            dropdown.SetValueWithoutNotify(QualitySettings.GetQualityLevel());
            dropdown.RefreshShownValue();
        }
        ConfigureToggle(fullscreenToggle, "60 FPS", Application.targetFrameRate == 60, SetFastMode);
        ConfigureToggle(windowedToggle, "Vibration", PlayerPrefs.GetInt("Mobile.Vibrate", 0) == 1, SetVibration);
    }

    // 두 토글을 독립적으로 선택할 수 있게 기존 그룹 연결을 해제한다.
    private static void ConfigureToggle(Toggle toggle, string title, bool value,
        UnityEngine.Events.UnityAction<bool> changed)
    {
        if (!toggle) return;
        toggle.group = null;
        var label = toggle.GetComponentInChildren<Text>(true);
        if (label)
        {
            label.text = WarriorLanguage.Local(title);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 30;
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 46);
        }
        toggle.SetIsOnWithoutNotify(value);
        toggle.onValueChanged.AddListener(changed);
    }

    // 60 FPS를 끄면 전력 소모를 줄이기 위해 30 FPS로 제한한다.
    private static void SetFastMode(bool fast)
    {
        Application.targetFrameRate = fast ? 60 : 30;
        PlayerPrefs.SetInt("Mobile.FPS", Application.targetFrameRate);
        PlayerPrefs.Save();
    }

    private static void SetVibration(bool enabled)
    {
        PlayerPrefs.SetInt("Mobile.Vibrate", enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (enabled) Handheld.Vibrate();
    }
}
