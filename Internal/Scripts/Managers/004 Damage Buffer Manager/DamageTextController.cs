using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DamageTextController : MonoBehaviour
{
    private TextMeshProUGUI tmpText;
    private RectTransform rectTransform;
    private Canvas canvas;
    private CanvasGroup canvasGroup;

    private float currentTime;

    #region MonoBehaviour
    private void Awake() {
        tmpText = GetComponentInChildren<TextMeshProUGUI>();
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        canvas = GetComponent<Canvas>();
    }
    #endregion

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    #region Initializer
    public void Manager_Initialize()
    {
        canvasGroup.alpha = 1f;
        rectTransform.localPosition = Vector3.zero;
        gameObject.SetActive(false);
    }

    public void Manager_ShowDamageText(int _damage, float _size, Vector2 _position, int _sortingOrder)
    {
        tmpText.text = _damage.ToString();
        tmpText.fontSize = _size;

        rectTransform.position = _position;
        currentTime = 0f;
        canvas.sortingOrder = _sortingOrder;
        canvasGroup.alpha = 1f;

        gameObject.SetActive(true);
        StartCoroutine(TextAnimationNormal());
    }
    #endregion

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    #region Animation Coroutine
    private IEnumerator TextAnimationNormal()
    {
        //Before fading out
        currentTime = 0f;
        float initialSpeed = Manager_DamageBuffer.Instance.textSpeed;

        while(currentTime <= Manager_DamageBuffer.Instance.timeToStartFade)
        {
            currentTime += Time.deltaTime;

            Vector2 currentPosition = rectTransform.position;
            currentPosition.y += initialSpeed * Time.deltaTime;
            rectTransform.position = currentPosition;

            yield return null;
        }

        //Start fade out
        currentTime = 0f;
        float timeToFadeOut = Manager_DamageBuffer.Instance.timeToFadeOut;

        while (currentTime <= timeToFadeOut)
        {
            currentTime += Time.deltaTime;
            float progress = currentTime / timeToFadeOut;

            float currentSpeed = (Manager_DamageBuffer.Instance.decelerateWhenFadeOut) ? 
              Mathf.Lerp(initialSpeed, 0, progress) : initialSpeed;


            Vector2 currentPosition = rectTransform.position;
            currentPosition.y += currentSpeed * Time.deltaTime;
            rectTransform.position = currentPosition;

            canvasGroup.alpha = 1f - progress;
            yield return null;
        }

        Manager_DamageBuffer.Instance.ReturnToPool(this);
        gameObject.SetActive(false);
    }

    #endregion
}
