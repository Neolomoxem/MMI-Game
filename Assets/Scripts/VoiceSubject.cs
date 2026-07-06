using UnityEngine;

public class VoiceSubject : MonoBehaviour
{
    [field: SerializeField] public string DisplayName { get; set; } = "Subject";
    [field: SerializeField] public string[] Keywords { get; set; } = new[] { "subject" };

    private VoiceCommandRegistry.Entity _entity;

    private void Start()
    {
        _entity = new VoiceCommandRegistry.Entity
        {
            Id = GetEntityId().ToString(),
            DisplayName = DisplayName,
            Keywords = Keywords
        };
        VoiceCommandRegistry.RegisterSubject(_entity);
    }

    private void OnDestroy()
    {
        VoiceCommandRegistry.UnregisterSubject(_entity);
    }
}
