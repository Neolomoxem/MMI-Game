using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(VoiceSubject))]
public class SousChefInteractable : MonoBehaviour, IInteractableRadial
{
    private VoiceCommandParser _commandParser;
    private VoiceSubject _voiceSubject;

    private void Start()
    {
        _commandParser = FindAnyObjectByType<VoiceCommandParser>();
        _voiceSubject = GetComponent<VoiceSubject>();

        if (_voiceSubject != null && _voiceSubject.DisplayName == "Subject")
        {
            _voiceSubject.DisplayName = "Sous Chef";
            _voiceSubject.Keywords = new[] { "sous chef", "chef" };
        }

        // Force a guaranteed interaction hitbox
        var hitBox = new GameObject("InteractionHitbox");
        hitBox.transform.SetParent(transform, false);
        hitBox.layer = LayerMask.NameToLayer("Default");
        var col = hitBox.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.height = 2f;
        col.radius = 0.6f;
        col.center = new Vector3(0, 1f, 0);
    }

    public RadialMenuOption[] GetInteractionOptions(GameObject interactor)
    {
        if (_commandParser == null)
        {
            _commandParser = FindAnyObjectByType<VoiceCommandParser>();
        }
        
        if (_commandParser == null) return null;

        var options = new List<RadialMenuOption>();
        var carry = interactor.GetComponent<PlayerCarry>();
        
        foreach (var predicate in VoiceCommandRegistry.Predicates.Keys)
        {
            string displayName = Capitalize(predicate);
            string capturedPredicate = predicate;

            var subOptions = new List<RadialMenuOption>();

            if (carry != null && carry.HeldVoiceObject != null)
            {
                string objName = $"this→{carry.HeldVoiceObject.DisplayName}";
                subOptions.Add(new RadialMenuOption($"[Holding] {carry.HeldVoiceObject.DisplayName}", null, () => 
                {
                    SimulateVoiceCommand(capturedPredicate, interactor, objName);
                }));
            }

            var distinctNames = new HashSet<string>();
            foreach (var entity in VoiceCommandRegistry.Objects)
            {
                distinctNames.Add(entity.DisplayName);
            }

            foreach (var objDisplayName in distinctNames)
            {
                string capturedObj = objDisplayName;
                subOptions.Add(new RadialMenuOption(capturedObj, null, () => 
                {
                    SimulateVoiceCommand(capturedPredicate, interactor, capturedObj);
                }));
            }

            if (subOptions.Count == 0)
            {
                subOptions.Add(new RadialMenuOption("(No Objects Available)", null, null));
            }

            options.Add(new RadialMenuOption(displayName, null, null, subOptions.ToArray()));
        }

        return options.ToArray();
    }

    private void SimulateVoiceCommand(string predicate, GameObject interactor, string objName)
    {
        if (_commandParser == null || _voiceSubject == null) return;

        var result = new VoiceCommandParser.ParseResult
        {
            matchType = "spo",
            predicate = predicate,
            subject = _voiceSubject.DisplayName,
            obj = objName,
            score = 100,
            rawText = $"[Menu Simulation] {_voiceSubject.DisplayName} {predicate} {objName}"
        };

        _commandParser.SimulateCommand(result);
    }

    private string Capitalize(string str)
    {
        if (string.IsNullOrEmpty(str)) return str;
        var parts = str.Split('_');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length > 0)
                parts[i] = char.ToUpper(parts[i][0]) + parts[i].Substring(1);
        }
        return string.Join(" ", parts);
    }
}
