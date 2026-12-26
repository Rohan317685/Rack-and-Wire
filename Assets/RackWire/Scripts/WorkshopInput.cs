using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using CommonUsages = UnityEngine.XR.CommonUsages;
#endif

namespace RackWire
{
    internal sealed class WorkshopInput
    {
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

        private void ReadButtons(bool select, bool remove)
        {
            Select = select && !previousSelect;
            Remove = remove && !previousRemove;
            previousSelect = select;
            previousRemove = remove;
        }
    }
}
