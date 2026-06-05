using UnityEngine;

public class SpawnedCreature : MonoBehaviour
{
    public GameObject SourcePrefab { get; private set; }

    public void Initialize(GameObject sourcePrefab)
    {
        SourcePrefab = sourcePrefab;
    }
}