using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hiệu ứng nút: rê chuột thì phóng nhẹ, nhấn thì thu nhỏ. Chạy cả khi Time.timeScale = 0 (menu pause).
// Gắn vào bất kỳ Button nào.
[RequireComponent(typeof(Selectable))]
public class UIButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.05f;
    [SerializeField] private float pressScale = 0.95f;
    [SerializeField] private float duration = 0.12f;

    private Selectable selectable;
    private Vector3 baseScale = Vector3.one;
    private bool hover;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        baseScale = transform.localScale;
    }

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = baseScale;
        hover = false;
    }

    private bool CanAnimate => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e) { hover = true; if (CanAnimate) To(hoverScale); }
    public void OnPointerExit(PointerEventData e) { hover = false; To(1f); }
    public void OnPointerDown(PointerEventData e) { if (CanAnimate) To(pressScale); }
    public void OnPointerUp(PointerEventData e) { if (CanAnimate) To(hover ? hoverScale : 1f); }

    private void To(float factor)
    {
        transform.DOKill();
        transform.DOScale(baseScale * factor, duration).SetEase(Ease.OutQuad).SetUpdate(true);
    }
}
