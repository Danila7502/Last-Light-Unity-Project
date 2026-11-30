using UnityEngine;
using UnityEngine.UI;

public class CrosshairController : MonoBehaviour
{
    [Header("UI")]
    public Image crosshairImage;
    public Color normalColor = Color.white;
    public Color interactColor = Color.yellow;

    [Header("Ray")]
    public float range = 3f;
    public Camera playerCamera;

    void Update()
    {
        // ≈сли камера или прицел не назначены Ч ничего не делаем
        if (playerCamera == null || crosshairImage == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (PlayerInteraction.RaycastTarget(ray, range, out RaycastHit hit))
        {
            // √воздь (провер€ем первым Ч он дочерний к двери)
            if (hit.collider.GetComponentInParent<Nail>() != null)
            {
                crosshairImage.color = interactColor;
                return;
            }


            //  одовый замок
            if (hit.collider.GetComponentInParent<KeypadController>() != null)
            {
                crosshairImage.color = interactColor;
                return;
            }

            // ящик
            if (hit.collider.GetComponentInParent<CrateLid>() != null)
            {
                crosshairImage.color = interactColor;
                return;
            }
            // ќбычный предмет
            if (hit.collider.GetComponentInParent<Interactable>() != null)
            {
                crosshairImage.color = interactColor;
                return;
            }

            // ƒверь
            if (hit.collider.GetComponentInParent<DoorController>() != null)
            {
                crosshairImage.color = interactColor;
                return;
            }
        }

        // Ќи во что интерактивное не попали Ч обычный цвет
        crosshairImage.color = normalColor;
    }
}