using UnityEngine;
using UnityEngine.EventSystems;

namespace Shooter
{
    /// <summary>
    /// On-screen Fire button for mobile: one shot per press.
    /// </summary>
    public class TouchFireButton : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData e)
        {
            if (GameInput.Instance != null) GameInput.Instance.QueueFire();
        }
    }
}
