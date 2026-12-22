using UnityEngine;

namespace IronCaravan.Runtime
{
    // Thin MonoBehaviour placing a wagon visual along the active branching rail route.
    public sealed class WagonView : MonoBehaviour
    {
        public void SetDistance(float distance)
        {
            SteppeTrackNetwork.SampleActiveRoute(distance, out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
