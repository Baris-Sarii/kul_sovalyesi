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
        if (instance != null)
        {
            Destroy(instance);
        }
        else { instance = this; }
    }

    public void Start()
    {
        bgMusic.Play();
    }

    public void DamageAudio()
    {
        if (!audioOn) return;
        GameObject damageAudioTemp = new GameObject();
        damageAudioTemp.AddComponent<AudioSource>();
        damageAudioTemp.GetComponent<AudioSource>().clip = damage;
        damageAudioTemp.GetComponent <AudioSource>().Play();
        float damageAudioLenght = damage.length;
        Destroy(damageAudioTemp, damageAudioLenght+0.5f);
    }

    public void CoinAudio()
    {
        if (!audioOn) return;
        GameObject coinAudioTemp = new GameObject();
        coinAudioTemp.AddComponent<AudioSource>();
        coinAudioTemp.GetComponent<AudioSource>().clip = collectCoin;
        coinAudioTemp.GetComponent<AudioSource>().Play();
        float coinAudioLenght = damage.length;
        Destroy(coinAudioTemp, coinAudioLenght + 0.5f);
    }

    public void HeartAudio()
    {
        if (!audioOn) return;
        GameObject HeartAudioTemp = new GameObject();
        HeartAudioTemp.AddComponent<AudioSource>();
        HeartAudioTemp.GetComponent<AudioSource>().clip = collectHeart;
        HeartAudioTemp.GetComponent<AudioSource>().Play();
        float HeartAudioLenght = damage.length;
        Destroy(HeartAudioTemp, HeartAudioLenght + 0.5f);
    }
    public void AttackAudio()
    {
        if (!audioOn) return;
        GameObject attackAudioTemp = new GameObject();
        attackAudioTemp.AddComponent<AudioSource>();
        attackAudioTemp.GetComponent<AudioSource>().clip = attack;
        attackAudioTemp.GetComponent<AudioSource>().Play();
        float HeartAudioLenght = damage.length;
        Destroy(attackAudioTemp, HeartAudioLenght + 0.5f);
    }

    public void AudioSettings()
    {
        audioOn = !audioOn;
        if (audioOn)
        {
            audioIcon.color = Color.white;
        }
        else
        {
            audioIcon.color = Color.black;
        }
    }

    public void MusicSettings()
    { 
        musicOn = !musicOn;
        if (musicOn)
        {
            musicIcon.color = Color.white;
            bgMusic.Play();
        }
        else
        {
            musicIcon.color = Color.black;
            bgMusic.Stop();
        }
    }
}
