using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Slayt 7: Thin MonoBehaviour.
    /// Vagonun 3D modelini dallanan/kavisli ray hattındaki konuma ve açıya yerleştirir.
    /// </summary>
    public sealed class WagonView : MonoBehaviour
    {
        public void SetDistance(float distance)
        {
            SteppeTrackNetwork.SampleActiveRoute(distance, out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
