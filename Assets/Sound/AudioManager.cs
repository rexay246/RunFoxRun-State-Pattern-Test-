using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [SerializeField] private AudioSource sfxObject;

    private void Awake()
    {
        instance = this;
    }

    public void PlaySFXClip(AudioClip audioClip, Transform spawnTransfrom, float volume, float totalTime = -1f, float pitch = 1f)
    {
        AudioSource audioSource = Instantiate(sfxObject, spawnTransfrom.position, Quaternion.identity);
        audioSource.clip = audioClip;
        audioSource.volume = volume;
        audioSource.Play();
        float clipLength = audioSource.clip.length;
        if (totalTime > -1f)
            clipLength = totalTime;
        Destroy(audioSource.gameObject, clipLength);
    }
}
