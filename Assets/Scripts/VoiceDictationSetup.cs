using UnityEngine;

/// <summary>
/// Auto-creates the VoiceDictationManager at runtime so no scene setup is required.
/// </summary>
public static class VoiceDictationSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (Object.FindAnyObjectByType<VoiceDictationManager>() != null)
            return; // already exists

        var go = new GameObject("VoiceManager", typeof(VoiceDictationManager), typeof(VoiceCommandParser), typeof(PlayerFocus));
        Object.DontDestroyOnLoad(go);
        Debug.Log("[VoiceDictationSetup] VoiceDictationManager auto-created.");
    }
}
