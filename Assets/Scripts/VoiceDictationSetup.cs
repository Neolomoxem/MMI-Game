using UnityEngine;

/// <summary>
/// Auto-creates the VoiceDictationManager at runtime so no scene setup is required.
/// </summary>
public static class VoiceDictationSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        var manager = Object.FindAnyObjectByType<VoiceDictationManager>();
        GameObject go;

        if (manager != null)
        {
            go = manager.gameObject;
        }
        else
        {
            go = new GameObject("VoiceManager");
            go.AddComponent<VoiceDictationManager>();
            Object.DontDestroyOnLoad(go);
            Debug.Log("[VoiceDictationSetup] VoiceDictationManager auto-created.");
        }

        if (Object.FindAnyObjectByType<VoiceCommandParser>() == null)
        {
            go.AddComponent<VoiceCommandParser>();
        }

    }
}
