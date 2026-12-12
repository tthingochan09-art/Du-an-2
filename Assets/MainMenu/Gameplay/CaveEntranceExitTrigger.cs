using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class CaveEntranceExitTrigger : MonoBehaviour
{
    [SerializeField] private ForestMissionFlow mission;
    private void OnTriggerEnter(Collider visitor) => mission.ReachCave(visitor);
    private void OnTriggerStay(Collider visitor) => mission.ReachCave(visitor);
}
