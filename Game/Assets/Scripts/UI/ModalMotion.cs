using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Temnolessk.UI
{
    internal static class ModalMotion
    {
        internal static CanvasGroup Group(RectTransform r)
        {var g=r.GetComponent<CanvasGroup>();return g?g:r.gameObject.AddComponent<CanvasGroup>();}
        // During the transition the overlay intercepts pointer input but no button can be submitted.
        internal static IEnumerator Move(RectTransform from,RectTransform to)
        {
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            CanvasGroup a=from?Group(from):null,b=to?Group(to):null;
            if(a){a.interactable=false;a.blocksRaycasts=true;}
            if(b){to.SetAsLastSibling();to.gameObject.SetActive(true);b.alpha=0;b.interactable=false;b.blocksRaycasts=true;}
            float duration=DialoguePreferences.Transitions ? .22f : 0f;
            float start=a?a.alpha:0;
            for(float t=0;t<duration;){t+=Time.unscaledDeltaTime;float k=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/duration));
                if(b)b.alpha=k;else if(a)a.alpha=Mathf.Lerp(start,0,k);yield return null;}
            if(a){a.alpha=0;a.blocksRaycasts=false;from.gameObject.SetActive(false);}
            if(b){b.alpha=1;b.interactable=true;b.blocksRaycasts=true;}
        }
    }
}
