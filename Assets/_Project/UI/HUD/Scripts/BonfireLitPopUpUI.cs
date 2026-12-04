using AshenMenu;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // EP104: надпись BONFIRE LIT — плавно появляется, держится 2 секунды и исчезает.
    // В стиле NieR — ACCESS POINT ACTIVATED / DATA SAVED; текст задаёт точка доступа.
    public class BonfireLitPopUpUI : MonoBehaviour
    {
        CanvasGroup canvas;
        public Text messageText;

        public void DisplayPopUp(string message)
        {
            if (messageText != null && !string.IsNullOrEmpty(message))
                messageText.text = Loc.T(message);

            DisplayBonfireLitPopUp();
        }

        private void Awake()
        {
            canvas = GetComponent<CanvasGroup>();
        }

        public void DisplayBonfireLitPopUp()
        {
            // В туториале объект включается внутри корутины, но корутину на выключенном объекте не запустить
            gameObject.SetActive(true);

            if (canvas == null)
                canvas = GetComponent<CanvasGroup>();

            StopAllCoroutines();
            StartCoroutine(FadeInPopUp());
        }

        IEnumerator FadeInPopUp()
        {
            for (float fade = 0.05f; fade < 1; fade = fade + 0.05f)
            {
                canvas.alpha = fade;
                yield return new WaitForSecondsRealtime(0.05f);
            }

            canvas.alpha = 1;
            StartCoroutine(FadeOutPopUp());
        }

        IEnumerator FadeOutPopUp()
        {
            //We wait 2 seconds before we begin to fade the pop up out
            yield return new WaitForSecondsRealtime(2);

            for (float fade = 1f; fade > 0; fade = fade - 0.05f)
            {
                canvas.alpha = fade;
                yield return new WaitForSecondsRealtime(0.05f);
            }

            canvas.alpha = 0;
            gameObject.SetActive(false);
        }
    }
}
