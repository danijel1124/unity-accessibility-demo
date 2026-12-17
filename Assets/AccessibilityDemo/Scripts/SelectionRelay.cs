using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AccessibilityDemo
{
    /// <summary>Reports when the uGUI event system selects this object (keyboard or mouse).</summary>
    public class SelectionRelay : MonoBehaviour, ISelectHandler
    {
        public event Action<GameObject> Selected;

        public void OnSelect(BaseEventData eventData) => Selected?.Invoke(gameObject);
    }
}
