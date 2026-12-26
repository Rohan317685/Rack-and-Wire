using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace RackWire
{
    internal sealed class WorkshopInput
    {
        private readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        private InputDevice controller;
        private bool previousSelect;
        private bool previousRemove;

        public Ray Ray { get; private set; }
        public bool Select { get; private set; }
        public bool Remove { get; private set; }
        public bool Spatial { get; private set; }

        public void Read(Camera camera)
        {
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position)
                && head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            {
                camera.transform.localPosition = position;
                camera.transform.localRotation = rotation;
            }

            if (!controller.isValid)
            {
                controller = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                if (!controller.isValid)
                    controller = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            }

            Spatial = controller.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 hand);
            if (Spatial && controller.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion aim))
            {
                Transform origin = camera.transform.parent;
                Ray = new Ray(origin.TransformPoint(hand), origin.TransformDirection(aim * Vector3.forward));
                controller.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger);
                controller.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondary);
                ReadButtons(trigger, secondary);
                return;
            }

            Spatial = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            Ray = camera.ScreenPointToRay(Input.mousePosition);
            ReadButtons(Input.GetMouseButton(0), Input.GetMouseButton(1));
#else
            Ray = new Ray(camera.transform.position, camera.transform.forward);
            ReadButtons(false, false);
#endif
        }

        public void SetTrackingOrigin(Transform origin)
        {
            SubsystemManager.GetSubsystems(subsystems);
            foreach (XRInputSubsystem subsystem in subsystems)
            {
                if (!subsystem.running)
                    continue;
                if (subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                    return;
                if ((subsystem.GetTrackingOriginMode() & TrackingOriginModeFlags.Floor) == 0)
                    origin.localPosition += Vector3.up * 1.55f;
                return;
            }
        }

        private void ReadButtons(bool select, bool remove)
        {
            Select = select && !previousSelect;
            Remove = remove && !previousRemove;
            previousSelect = select;
            previousRemove = remove;
        }
    }
}
