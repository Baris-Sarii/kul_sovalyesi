using UnityEngine;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;
    [SerializeField] AudioSource bgMusic;
    [SerializeField] AudioClip damage, collectCoin, collectHeart, attack;
    bool audioOn = true, musicOn = true;
    [SerializeField] Image musicIcon, audioIcon;

    public void Awake()
    {
        // Düzeltme: eski kod yanlış nesneyi (eski instance'ın component'ini) yok ediyordu.
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    public void Start()
    {
        if (bgMusic != null) bgMusic.Play();
    }

    // Düzeltme: her ses için kendi uzunluğu kullanılıyor (eskiden hepsi damage.length kullanıyordu).
    void PlayClip(AudioClip clip)
    {
        if (!audioOn || clip == null) return;
        GameObject temp = new GameObject("TempAudio_" + clip.name);
        AudioSource source = temp.AddComponent<AudioSource>();
        source.clip = clip;
        source.Play();
        Destroy(temp, clip.length + 0.1f);
    }

    public void DamageAudio() => PlayClip(damage);
    public void CoinAudio() => PlayClip(collectCoin);
    public void HeartAudio() => PlayClip(collectHeart);
    public void AttackAudio() => PlayClip(attack);

    public void AudioSettings()
    {
        audioOn = !audioOn;
        if (audioIcon != null) audioIcon.color = audioOn ? Color.white : Color.black;
    }

    public void MusicSettings()
    {
        musicOn = !musicOn;
        if (musicIcon != null) musicIcon.color = musicOn ? Color.white : Color.black;
        if (bgMusic == null) return;
        if (musicOn) bgMusic.Play(); else bgMusic.Stop();
    }
}
