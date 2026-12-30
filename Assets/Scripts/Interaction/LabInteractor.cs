using System;
using UnityEngine;

namespace Bai25.Interaction
{
    // Both control schemes notify the same HUD, slot highlights and audio.
    public abstract class LabInteractor : MonoBehaviour
    {
        public abstract bool IsHandlingDevice { get; }
        internal virtual string FormatControls(string text) => text;

        public event Action BlackboardInteracted;
        public event Action ReportRequested;
        public event Action<InteractableObject> HeldDeviceChanged;
        public event Action<InteractableObject> ErrorFeedbackTriggered;
        public event Action<InteractableObject> DevicePunched;

        protected void RequestGuide() => BlackboardInteracted?.Invoke();
        protected void RequestReport() => ReportRequested?.Invoke();
        protected void NotifyHeld(InteractableObject target) => HeldDeviceChanged?.Invoke(target);
        protected void NotifyError(InteractableObject target) => ErrorFeedbackTriggered?.Invoke(target);
        protected void NotifyUse(InteractableObject target) => DevicePunched?.Invoke(target);
    }
}
