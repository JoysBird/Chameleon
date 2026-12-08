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
        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.RemoveListener(SelectFullscreen);
        if (windowedToggle != null)
            windowedToggle.onValueChanged.RemoveListener(SelectWindowed);
    }

    // 기존 드롭다운 연결을 통해 선택한 해상도를 적용한다.
    public void ChangeResolution(int index)
    {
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
}
