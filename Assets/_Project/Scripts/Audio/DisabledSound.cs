using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeadRoute
{
    public sealed class DisabledSound : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left && !GetComponent<Button>().interactable)
                AudioManager.Play(Cue.Denied);
        }
    }
}
