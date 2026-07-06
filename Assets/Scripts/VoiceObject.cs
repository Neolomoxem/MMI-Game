using UnityEngine;

public class VoiceObject : MonoBehaviour
{
    [field: SerializeField] public string DisplayName { get; set; } = "Object";
    [field: SerializeField] public string[] Keywords { get; set; } = new[] { "object" };

    private VoiceCommandRegistry.Entity _entity;

    private void Start()
    {
        _entity = new VoiceCommandRegistry.Entity
        {
            Id = GetEntityId().ToString(),
            DisplayName = DisplayName,
            Keywords = Keywords
        };
        VoiceCommandRegistry.RegisterObject(_entity);
    }

    private void OnDestroy()
    {
        VoiceCommandRegistry.UnregisterObject(_entity);
    }
}
