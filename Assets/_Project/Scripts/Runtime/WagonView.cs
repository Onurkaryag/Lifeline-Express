using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Slayt 7: Thin MonoBehaviour.
    /// Sadece vagonun 3D modelini ray üzerindeki mesafeye yerleştirir.
    /// </summary>
    public sealed class WagonView : MonoBehaviour
    {
        public void SetDistance(float distance)
        {
            transform.position = new Vector3(0f, 0.5f, distance);
        }
    }
}
