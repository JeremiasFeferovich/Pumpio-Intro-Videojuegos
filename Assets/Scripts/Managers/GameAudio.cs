using UnityEngine;

// Música: Kevin MacLeod "Local Forecast - Elevator" — incompetech.com (Creative Commons By Attribution 3.0)
// SFX: SoundBible.com (revisá licencia en el sitio; uso típico con atribución en créditos).
public class GameAudio : Singleton<GameAudio>
{
    protected override bool PersistAcrossScenes => true;

    public static GameAudio EnsureInstance()
    {
        if (instance != null)
            return instance;

        GameObject go = new GameObject("GameAudio");
        go.AddComponent<GameAudio>(); // base.Awake setea instance y DontDestroyOnLoad
        return instance;
    }

    public static void WarmUp()
    {
        _ = EnsureInstance();
    }

    [SerializeField] AudioClip musicClip;
    [SerializeField] AudioClip sfxDinoEscaped;
    [SerializeField] AudioClip sfxEnemyEscaped;
    [SerializeField] AudioClip sfxBulletHit;
    [SerializeField] AudioClip sfxTowerShoot;
    [SerializeField] AudioClip sfxTowerPlaced;
    [SerializeField] AudioClip sfxEggReturned;
    [SerializeField] AudioClip sfxBossSpawn;

    [Range(0f, 1f)] [SerializeField] float musicVolume = 0.38f;
    [Range(0f, 1f)] [SerializeField] float sfxVolume = 1f;

    AudioSource _music;
    AudioSource _sfx;

    protected override void OnSingletonAwake()
    {
        _music = gameObject.AddComponent<AudioSource>();
        _music.loop = true;
        _music.playOnAwake = false;
        _music.volume = musicVolume;
        _music.spatialBlend = 0f;

        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.loop = false;
        _sfx.playOnAwake = false;
        _sfx.volume = sfxVolume;
        _sfx.spatialBlend = 0f;
        _sfx.priority = 10;
        _music.priority = 200;

        if (musicClip == null)
            musicClip = Resources.Load<AudioClip>("Audio/music");
        if (sfxDinoEscaped == null)
            sfxDinoEscaped = Resources.Load<AudioClip>("Audio/sfx_escape");
        if (sfxEnemyEscaped == null)
            sfxEnemyEscaped = Resources.Load<AudioClip>("Audio/sfx_enemy_escape");
        if (sfxBulletHit == null)
            sfxBulletHit = Resources.Load<AudioClip>("Audio/sfx_bullet_hit");
        if (sfxTowerShoot == null)
            sfxTowerShoot = Resources.Load<AudioClip>("Audio/sfx_tower_shoot");
        if (sfxTowerPlaced == null)
            sfxTowerPlaced = Resources.Load<AudioClip>("Audio/sfx_tower_place");
        if (sfxEggReturned == null)
            sfxEggReturned = Resources.Load<AudioClip>("Audio/sfx_egg");
        if (sfxBossSpawn == null)
            sfxBossSpawn = ProceduralAudio.BuildBossSpawnRoar(0.65f, 44100);

        if (musicClip == null)
            musicClip = ProceduralAudio.BuildCheerfulMusicLoop(14f, 44100);

        if (sfxBulletHit == null)
            sfxBulletHit = ProceduralAudio.BuildBulletImpactCrack(0.08f, 44100);
        if (sfxTowerShoot == null)
            sfxTowerShoot = ProceduralAudio.BuildTowerShootSnap(0.042f, 44100);
        if (sfxTowerPlaced == null)
            sfxTowerPlaced = ProceduralAudio.BuildHammerPlaceTap(0.14f, 44100);
        if (sfxEnemyEscaped == null)
            sfxEnemyEscaped = ProceduralAudio.BuildEnemyEscapedWhoosh(0.38f, 44100);

        _music.clip = musicClip;
        _music.Play();
    }

    void Start()
    {
        if (EventManager.instance != null)
        {
            EventManager.instance.OnGameOver += OnGameOverOrVictory;
            EventManager.instance.OnVictory += OnGameOverOrVictory;
        }
    }

    void OnDestroy()
    {
        if (EventManager.instance != null)
        {
            EventManager.instance.OnGameOver -= OnGameOverOrVictory;
            EventManager.instance.OnVictory -= OnGameOverOrVictory;
        }
    }

    void OnGameOverOrVictory()
    {
        if (_music != null)
            _music.Pause();
    }

    public void PlayTowerShoot()
    {
        if (_sfx != null && sfxTowerShoot != null)
            _sfx.PlayOneShot(sfxTowerShoot, sfxVolume * 0.42f);
    }

    public void PlayTowerPlaced()
    {
        if (_sfx != null && sfxTowerPlaced != null)
            _sfx.PlayOneShot(sfxTowerPlaced, sfxVolume * 1f);
    }

    public void PlayEnemyEscaped()
    {
        if (_sfx != null && sfxEnemyEscaped != null)
            _sfx.PlayOneShot(sfxEnemyEscaped, sfxVolume * 0.92f);
    }

    public void PlayDinosaurEscaped()
    {
        PlayEnemyEscaped();
    }

    public void PlayBulletHitEnemy()
    {
        if (_sfx != null && sfxBulletHit != null)
            _sfx.PlayOneShot(sfxBulletHit, sfxVolume * 0.48f);
    }

    public void PlayEggReturned()
    {
        if (_sfx != null && sfxEggReturned != null)
            _sfx.PlayOneShot(sfxEggReturned, sfxVolume * 0.9f);
    }

    public void PlayBossSpawn()
    {
        if (_sfx != null && sfxBossSpawn != null)
            _sfx.PlayOneShot(sfxBossSpawn, sfxVolume * 0.95f);
    }
}
