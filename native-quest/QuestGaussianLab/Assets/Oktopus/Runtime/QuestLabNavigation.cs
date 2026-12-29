using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Oktopus.QuestLab
{
    public sealed class QuestLabNavigation : MonoBehaviour
    {
        public Transform head;
        [Range(0, 2)] public float speed = 0.8f;
        [Range(15, 60)] public float turnDegrees = 30f;
        bool turnLatched;
        readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();

        IEnumerator Start()
        {
            // Prefer floor-relative tracking once OpenXR is initialized.
            for (int i = 0; i < 50; i++)
            {
                inputs.Clear();
                SubsystemManager.GetSubsystems(inputs);
                foreach (var input in inputs)
                    if (input.running && input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                        yield break;
                yield return new WaitForSecondsRealtime(0.2f);
            }
            Debug.LogWarning("[QuestLab] Floor tracking unavailable; verify camera height.");
        }

        void Update()
        {
            if (!head || !XRSettings.isDeviceActive) return;
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (left.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 move) && move.magnitude > 0.2f)
            {
                Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                transform.position += (forward * move.y + right * move.x) * speed * Time.deltaTime;
            }
            var hand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!hand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 turn)) return;
            if (Mathf.Abs(turn.x) < 0.3f) turnLatched = false;
            if (!turnLatched && Mathf.Abs(turn.x) > 0.75f)
            {
                transform.RotateAround(head.position, Vector3.up, Mathf.Sign(turn.x) * turnDegrees);
                turnLatched = true;
            }
        }
    }
}
