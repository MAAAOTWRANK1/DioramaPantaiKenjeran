using UnityEngine;

/// <summary>Area dalam rumah dan teras. Di sini rumah tidak disorot kuning.</summary>
public sealed class HouseZone : MonoBehaviour
{
    public bool Contains(Vector3 world)
    {
        Vector3 p = transform.InverseTransformPoint(world);
        return Mathf.Abs(p.x) < 2.9f && p.z > -2.3f && p.z < 3.8f && p.y > 1.5f && p.y < 4.3f;
    }
}
