using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Янтарная линия под пунктом меню при наведении мыши или выборе с клавиатуры/геймпада
public class MenuItemFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    RectTransform line;
    Text text;
    RectTransform self;
    bool hovered;
    bool selected;
    float amount;

    void Awake()
    {
        self = (RectTransform)transform;
        text = GetComponent<Text>();

        line = UIFactory.CreateRect("Underline", transform);
        line.anchorMin = Vector2.zero;
        line.anchorMax = Vector2.zero;
        line.pivot = new Vector2(0f, 0.5f);
        line.anchoredPosition = new Vector2(0f, 4f);
        line.sizeDelta = new Vector2(0f, 2f);

        var img = line.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 0.78f, 0.40f, 0.9f);
        img.raycastTarget = false;
    }

    void Update()
    {
        float target = (hovered || selected) ? 1f : 0f;
        amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 6f);

        float width = text != null ? text.preferredWidth : self.rect.width;
        float x = 0f;
        if (text != null && text.alignment == TextAnchor.MiddleCenter)
            x = (self.rect.width - width) * 0.5f;

        line.anchoredPosition = new Vector2(x, 4f);
        line.sizeDelta = new Vector2(width * amount, 2f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
    }
}
