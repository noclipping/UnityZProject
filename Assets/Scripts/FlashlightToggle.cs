using UnityEngine;

public class FlashlightToggle : MonoBehaviour
{
    [Header("Input")]
    public KeyCode toggleKey = KeyCode.F;

    [Header("Light")]
    public Light flashlight;
    public bool startOn = false;

    [Header("Audio (Optional)")]
    public AudioSource audioSource;
    public AudioClip toggleOnClip;
    public AudioClip toggleOffClip;

    void Awake()
    {
        if (!flashlight)
            flashlight = GetComponentInChildren<Light>(true);

        if (flashlight)
            flashlight.enabled = startOn;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            Toggle();
        }
    }

    public void Toggle()
    {
        if (!flashlight) return;

        flashlight.enabled = !flashlight.enabled;

        if (audioSource)
        {
            var clip = flashlight.enabled ? toggleOnClip : toggleOffClip;
            if (clip) audioSource.PlayOneShot(clip);
        }
    }
}
