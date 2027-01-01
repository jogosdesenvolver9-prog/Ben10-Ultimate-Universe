using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace OmnitrixV5.Ar
{
    public sealed class ManualPlacementInput : MonoBehaviour
    {
        [SerializeField] private WristAnchorController wristAnchor;
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        public void SetWristAnchor(WristAnchorController controller) => wristAnchor = controller;

        private void Update()
        {
            if (wristAnchor == null || !wristAnchor.ManualMode) return;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                Vector2 position = Touchscreen.current.primaryTouch.position.ReadValue();
                if (!PointerHitsUi(position)) wristAnchor.PlaceManualAt(position);
                return;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 position = Mouse.current.position.ReadValue();
                if (!PointerHitsUi(position)) wristAnchor.PlaceManualAt(position);
            }
        }

        private bool PointerHitsUi(Vector2 position)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            PointerEventData pointer = new PointerEventData(eventSystem) { position = position };
            _uiHits.Clear();
            eventSystem.RaycastAll(pointer, _uiHits);
            return _uiHits.Count > 0;
        }
    }
}
