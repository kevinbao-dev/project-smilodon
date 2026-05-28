using UnityEngine;

public class BuildSnapPoint : MonoBehaviour
{
    public BuildableSnapType snapType;
    public bool IsOccupied { get; private set; }

    public void SetOccupied(bool occupied)
    {
        IsOccupied = occupied;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = !occupied;
        }
    }
    //TODO  remove
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;

        Gizmos.DrawRay(
            transform.position,
            transform.forward * 2.0f
        );

        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(transform.position + transform.forward * 2f, 0.08f);
    }
}