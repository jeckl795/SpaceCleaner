using UnityEngine;
using UnityEngine.UI;

public sealed class ButtonInteractableTransition : MonoBehaviour
{
    public enum TransitionType
    {
        Color,
        Sprite
    }

    [SerializeField] private Button targetButton;
    [SerializeField] private MaskableGraphic graphic;
    [SerializeField] private TransitionType transitionType = TransitionType.Color;
    [SerializeField] private Sprite disabledSprite;
    [SerializeField] private Color disabledTextColor = Color.red;

    private Image targetImage;
    private Color interactableGraphicColor;
    private Sprite interactableSprite;
    private bool previousInteractable;
    private bool initialized;

    private void Awake()
    {
        if (targetButton == null)
        {
            Debug.LogError("Assign a target button in the Inspector.", this);
            enabled = false;
            return;
        }

        if (graphic == null)
        {
            Debug.LogError("Assign a target graphic in the Inspector.", this);
            enabled = false;
            return;
        }

        if (transitionType == TransitionType.Sprite)
        {
            targetImage = graphic as Image;
            if (targetImage == null || disabledSprite == null)
            {
                Debug.LogError("Sprite transitions require an Image graphic and a disabled sprite.", this);
                enabled = false;
                return;
            }
        }

        interactableGraphicColor = graphic.color;
        if (targetImage != null) interactableSprite = targetImage.sprite;

        initialized = true;
        Refresh();
    }

    private void OnEnable()
    {
        if (initialized) Refresh();
    }

    private void Start()
    {
        Refresh();
    }

    private void Update()
    {
        if (targetButton.interactable != previousInteractable) Refresh();
    }

    private void Refresh()
    {
        bool isInteractable = targetButton.interactable;
        if (transitionType == TransitionType.Color)
        {
            graphic.color = isInteractable ? interactableGraphicColor : disabledTextColor;
        }
        else
        {
            targetImage.sprite = isInteractable ? interactableSprite : disabledSprite;
        }

        previousInteractable = isInteractable;
    }
}
