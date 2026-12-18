using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class BGMManager : MonoBehaviour
{
    // 게임 전체에서 하나의 BGMManager만 존재하도록 관리한다.
    public static BGMManager Instance { get; private set; }

    // 메인메뉴, 옵션, 맵, 이벤트에서 사용할 음악이다.
    [Header("BGM 1 - 메인메뉴, 맵, 이벤트")]
    public AudioClip mainBGM;

    // 일반 전투와 보스 전투에서 사용할 음악이다.
    [Header("BGM 2 - 전투")]
    public AudioClip battleBGM;

    // 게임의 최종 승리 및 패배 화면에서 사용할 음악이다.
    [Header("BGM 3 - 게임 결산")]
    public AudioClip resultBGM;

    // Inspector에서 배경음악의 전체 볼륨을 설정한다.
    [Header("BGM 볼륨")]
    [Range(0f, 1f)]
    public float bgmVolume = 0.5f;

    // 실제로 음악을 재생하는 컴포넌트이다.
    private AudioSource audioSource;

    // 게임이 시작되면 BGMManager의 초기 설정을 진행한다.
    private void Awake()
    {
        // 이미 BGMManager가 존재한다면 새로 생성된 오브젝트를 제거한다.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 현재 오브젝트를 게임 전체의 BGMManager로 등록한다.
        Instance = this;

        // 씬이 변경되어도 해당 오브젝트가 삭제되지 않도록 한다.
        DontDestroyOnLoad(gameObject);

        // 현재 오브젝트에 부착된 AudioSource를 가져온다.
        audioSource = GetComponent<AudioSource>();

        // 음악의 자동 재생을 해제한다.
        audioSource.playOnAwake = false;

        // 음악이 끝나면 처음부터 반복 재생한다.
        audioSource.loop = true;

        // 위치와 거리에 영향을 받지 않는 2D 사운드로 설정한다.
        audioSource.spatialBlend = 0f;

        // Inspector에서 설정한 볼륨을 적용한다.
        audioSource.volume = bgmVolume;
    }

    // 오브젝트가 활성화되면 씬 변경을 감지하도록 등록한다.
    private void OnEnable()
    {
        // 중복 생성된 매니저는 이벤트에 등록하지 않는다.
        if (Instance != this)
            return;

        // 활성 씬이 변경될 때마다 OnSceneChanged를 실행한다.
        SceneManager.activeSceneChanged += OnSceneChanged;

        // 게임을 처음 실행한 씬에 맞는 음악을 재생한다.
        ChangeBGM(SceneManager.GetActiveScene().name);
    }

    // 오브젝트가 비활성화되면 씬 변경 감지를 해제한다.
    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnSceneChanged;
    }

    // 활성 씬이 변경되었을 때 실행되는 메서드이다.
    private void OnSceneChanged(Scene previousScene, Scene newScene)
    {
        // 새로 이동한 씬의 이름을 전달한다.
        ChangeBGM(newScene.name);
    }

    // 현재 씬의 이름을 확인하여 재생할 음악을 결정한다.
    private void ChangeBGM(string sceneName)
    {
        switch (sceneName)
        {
            // 메인메뉴, 옵션, 맵, 이벤트에서는 BGM 1을 재생한다.
            case "01MainMenuScene":
            case "02OptionScene":
            case "03MapScene":
            case "06EventScene":
                PlayBGM(mainBGM);
                break;

            // 전투 씬에서는 BGM 2를 재생한다.
            case "04BattleScene":
                PlayBGM(battleBGM);
                break;

            // 최종 승리 및 패배 씬에서는 BGM 3을 재생한다.
            case "07VictoryScene":
            case "08DefeatScene":
                PlayBGM(resultBGM);
                break;
        }
    }

    // 전달받은 배경음악을 실제로 재생한다.
    private void PlayBGM(AudioClip newBGM)
    {
        // Inspector에 음악이 연결되지 않았다면 경고를 출력한다.
        if (newBGM == null)
        {
            audioSource.Stop();
            Debug.LogWarning("BGM이 연결되지 않았습니다.", this);
            return;
        }

        // 현재 같은 음악이 재생 중이라면 이어서 재생한다.
        if (audioSource.clip == newBGM && audioSource.isPlaying)
            return;

        // 기존에 재생하던 음악을 정지한다.
        audioSource.Stop();

        // 새롭게 재생할 음악을 지정한다.
        audioSource.clip = newBGM;

        // 지정한 음악을 재생한다.
        audioSource.Play();
    }

    // 외부에서 배경음악의 볼륨을 변경할 때 사용하는 메서드이다.
    public void SetBGMVolume(float volume)
    {
        // 볼륨이 0~1 사이의 값을 유지하도록 제한한다.
        bgmVolume = Mathf.Clamp01(volume);

        // 변경한 볼륨을 실제 AudioSource에 적용한다.
        audioSource.volume = bgmVolume;
    }
}