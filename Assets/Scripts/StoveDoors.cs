using UnityEngine;

public class StoveDoors : MonoBehaviour
{
    [SerializeField] private Transform upperDoor;
    [SerializeField] private Transform lowerDoor;

    [Header("Звук")]
    public AudioClip stoveDoorSound; // Звук открытия/закрытия (скрип металла)

    private void Awake()
    {
        AddDoor(upperDoor, "Верхняя дверца", 3.85f, 0.28f);
        AddDoor(lowerDoor, "Нижняя дверца", 3.075f, 0.13f);
    }

    private void AddDoor(Transform door, string doorName, float height, float halfHeight)
    {
        if (door == null)
            return;

        var hinge = new GameObject(doorName);
        hinge.transform.SetParent(transform, false);
        // The model's right-hand hinges share the same vertical axis.
        hinge.transform.localPosition = new Vector3(5.861f, height, 1.648f);
        door.SetParent(hinge.transform, true);

        var hitbox = hinge.AddComponent<BoxCollider>();
        hitbox.center = new Vector3(0.17f, 0f, 0.30f);
        hitbox.size = new Vector3(0.37f, halfHeight * 2f, 0.64f);
        hitbox.isTrigger = true;

        var controller = hinge.AddComponent<DoorController>();
        controller.openAngle = -95f;
        controller.openSpeed = 9f;
        
        // === НОВОЕ: Передаём звук в DoorController ===
        if (stoveDoorSound != null)
        {
            controller.openSound = stoveDoorSound;
        }
        // =============================================

        hinge.AddComponent<WorldAction>().Configure(
            () => "Нажмите E — " + (controller.isLocked ? "дверца заперта" : (controller.IsOpen ? "закрыть дверцу" : "открыть дверцу")), // Добавлена проверка isLocked для безопасности
            controller.Interact);
    }
}