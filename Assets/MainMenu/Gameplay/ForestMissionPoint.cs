using TMPro;
using UnityEngine;

public sealed class ForestMissionPoint : MonoBehaviour
{
    [SerializeField] private ForestMissionFlow.Interaction kind;
    [SerializeField] private string actionLabel;
    [SerializeField] private TMP_Text plate;
    public ForestMissionFlow.Interaction Kind => kind;
    public string ActionLabel => actionLabel;
    public bool HasPlate => plate != null;
    public string PlateText => plate != null ? plate.text : null;
    public void ConfigurePlate(string value)
    {
        if (plate != null)
            GameLanguage.SetText(plate, value);
    }
}
