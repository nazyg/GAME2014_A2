using UnityEngine;
using UnityEngine.SceneManagement;

// plays the music of each scene and all the sound effects
// it stays alive between scenes (DontDestroyOnLoad) and changes the song when a new scene loads
// any script can call SoundManager.PlaySfx(SoundManager.Sound.Jump)
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    // the sfxClips array in the inspector has to be in this same order
    public enum Sound
    {
        Click, Back, Jump, Shoot, EnemyShoot, PlayerHit, EnemyHit, Explosion,
        Chip, PowerUp, Heal, Bounce, Crumble, Checkpoint, LevelComplete, GameOver, Laser
    }

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Sound Effects (same order as the Sound enum)")]
    [SerializeField] private AudioClip[] sfxClips;

    [Header("Music (one song per scene)")]
    [SerializeField] private string[] musicKeys;     // scene names
    [SerializeField] private AudioClip[] musicClips;

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.45f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.8f;

    void Awake()
    {
        // only one sound manager, the one from the first scene stays
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource.loop = true;
        musicSource.volume = musicVolume;
        sfxSource.volume = sfxVolume;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        PlayMusic(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusic(scene.name);
    }

    // finds the song for this key (scene name) and plays it
    public void PlayMusic(string key)
    {
        for (int i = 0; i < musicKeys.Length; i++)
        {
            if (musicKeys[i] != key) continue;

            // same song already playing -> dont restart it
            if (musicSource.clip == musicClips[i] && musicSource.isPlaying) return;

            musicSource.clip = musicClips[i];
            musicSource.Play();
            return;
        }
    }

    public void Play(Sound sound)
    {
        int index = (int)sound;
        if (index < sfxClips.Length && sfxClips[index] != null)
        {
            // PlayOneShot so sounds can overlap
            sfxSource.PlayOneShot(sfxClips[index]);
        }
    }

    // short way to call it without checking for null every time
    public static void PlaySfx(Sound sound)
    {
        if (Instance != null) Instance.Play(sound);
    }
}
