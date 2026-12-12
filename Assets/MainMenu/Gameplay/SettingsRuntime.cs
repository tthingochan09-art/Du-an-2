using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

internal static class SettingsRuntime
{
    private static InputActionMap player;
    private static AudioMixer mixer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        player?.Disable();
        player = null;
        mixer = null;
    }

    private static InputActionMap Player
    {
        get
        {
            if (player != null) return player;
            var asset = Resources.Load<InputActionAsset>("GameControls");
            if (asset == null) return null;
            string overrides = PlayerPrefs.GetString("CustomKeyBindings", "");
            asset.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(overrides)) asset.LoadBindingOverridesFromJson(overrides);
            player = asset.FindActionMap("Player", true);
            player.Enable();
            return player;
        }
    }

    private static bool Held(string name) => Player?.FindAction(name)?.IsPressed() == true;
    private static bool Pressed(string name) => Player?.FindAction(name)?.WasPressedThisFrame() == true;

    internal static Vector2 Move => new Vector2((Held("MoveRight") ? 1 : 0) - (Held("MoveLeft") ? 1 : 0),
        (Held("MoveForward") ? 1 : 0) - (Held("MoveBackward") ? 1 : 0));
    internal static bool Run => Held("Run");
    internal static bool Pause => Pressed("Pause") || Keyboard.current?.escapeKey.wasPressedThisFrame == true;
    internal static bool Interact => Pressed("Interact") || Keyboard.current?.eKey.wasPressedThisFrame == true;
    internal static bool Hints => PlayerPrefs.GetInt("ShowHints", 1) == 1;
    internal static bool Crosshair => PlayerPrefs.GetInt(InterfaceSettings.CrosshairKey, 1) == 1;
    internal static bool Objectives => PlayerPrefs.GetInt(InterfaceSettings.ObjectiveKey, 1) == 1;
    internal static float HudOpacity => Mathf.Clamp01(PlayerPrefs.GetFloat(InterfaceSettings.HUDOpacityKey, 1f));

    internal static Vector2 MouseLook(Vector2 delta, float scale)
    {
        float sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(ControlsSettings.SensitivityKey, 1f), .1f, 5f);
        if (PlayerPrefs.GetInt("InvertCameraY", 0) == 1) delta.y = -delta.y;
        return delta * (scale * sensitivity);
    }

    internal static float VerticalMovement(CharacterController controller, ref float jumpSpeed)
    {
        if (controller.isGrounded)
            jumpSpeed = Pressed("Jump") ? 5f : 0f;
        else if (jumpSpeed != 0)
            jumpSpeed -= 20f * Time.deltaTime;
        return jumpSpeed != 0 ? jumpSpeed : -8f;
    }

    internal static void ApplyFov(Camera camera)
    {
        if (camera != null && PlayerPrefs.HasKey("CameraFOV"))
            camera.fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat("CameraFOV"), 50f, 100f);
    }

    internal static readonly string[] VolumeParameters = { "MasterVolume", "MusicVolume", "SFXVolume", "AmbientVolume" };
    internal static readonly string[] VolumeKeys = { "AudioMaster", "AudioMusic", "AudioSFX", "AudioAmbient" };
    internal static readonly float[] VolumeDefaults = { 1f, .7f, .8f, .6f };

    internal static float ToDecibels(float value) =>
        value <= .0001f ? -80f : Mathf.Clamp(20f * Mathf.Log10(value), -80f, 0f);

    internal static void ApplySavedAudio()
    {
        if (mixer == null) mixer = Resources.Load<AudioMixer>("GameAudioMixer");
        if (mixer == null) return;
        for (int i = 0; i < VolumeKeys.Length; i++)
            mixer.SetFloat(VolumeParameters[i], ToDecibels(Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKeys[i], VolumeDefaults[i]))));
    }
}
