using UnityEngine;

public class ResolutionManager : MonoBehaviour
{
    // 드롭다운에 입력한 순서와 같은 순서로 해상도를 등록한다.
    private readonly Vector2Int[] resolutions =
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720)
    };

    // 드롭다운에서 선택한 번호를 받아 현재 화면 모드에 적용한다.
    public void ChangeResolution(int index)
    {
        if (index < 0 || index >= resolutions.Length)
            return;

        Vector2Int size = resolutions[index];
        Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
    }
}