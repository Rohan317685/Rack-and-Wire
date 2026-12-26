using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using InputUsage = UnityEngine.InputSystem.CommonUsages;
using CommonUsages = UnityEngine.XR.CommonUsages;
#endif

namespace RackWire
{
    internal sealed class WorkshopInput
    {
        private readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        private UnityEngine.XR.InputDevice controller;
        private bool previousSelect;
        private bool previousRemove;

        public Ray Ray { get; private set; }
        public bool Select { get; private set; }
        public bool Remove { get; private set; }
        public bool Spatial { get; private set; }

        public void Read(Camera camera)
        {
            UnityEngine.XR.InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position)
                && head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            {
                camera.transform.localPosition = position;
                camera.transform.localRotation = rotation;
            }

#if ENABLE_INPUT_SYSTEM
            if (ReadOpenXrController(camera.transform.parent))
                return;
#endif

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
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            Ray = mouse == null ? new Ray(camera.transform.position, camera.transform.forward)
                : camera.ScreenPointToRay(mouse.position.ReadValue());
            ReadButtons(mouse != null && mouse.leftButton.isPressed, mouse != null && mouse.rightButton.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
            Ray = camera.ScreenPointToRay(Input.mousePosition);
            ReadButtons(Input.GetMouseButton(0), Input.GetMouseButton(1));
#else
            Ray = new Ray(camera.transform.position, camera.transform.forward);
            ReadButtons(false, false);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private bool ReadOpenXrController(Transform origin)
        {
            XRController hand = InputSystem.GetDevice<XRController>(InputUsage.RightHand);
            if (hand == null || !hand.isTracked.isPressed)
                hand = InputSystem.GetDevice<XRController>(InputUsage.LeftHand);
            if (hand == null || !hand.isTracked.isPressed)
                return false;

            Vector3 position = (hand.TryGetChildControl<Vector3Control>("pointerPosition") ?? hand.devicePosition).ReadValue();
            Quaternion aim = (hand.TryGetChildControl<QuaternionControl>("pointerRotation") ?? hand.deviceRotation).ReadValue();
            Ray = new Ray(origin.TransformPoint(position), origin.TransformDirection(aim * Vector3.forward));
            Spatial = true;
            ReadButtons(hand.TryGetChildControl<ButtonControl>("triggerPressed")?.isPressed == true,
                hand.TryGetChildControl<ButtonControl>("secondaryButton")?.isPressed == true);
            return true;
        }
#endif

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
