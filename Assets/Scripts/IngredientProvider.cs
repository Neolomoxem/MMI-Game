using UnityEngine;

public class IngredientProvider : MonoBehaviour, IInteractableRadial
{
    public Transform spawnPoint;

    public RadialMenuOption[] GetInteractionOptions(GameObject interactor)
    {
        var playerCarry = interactor.GetComponent<PlayerCarry>();

        return new RadialMenuOption[]
        {
            new RadialMenuOption("Get Tomato", null, () => SpawnIngredient("Tomato", playerCarry)),
            new RadialMenuOption("Get Lettuce", null, () => SpawnIngredient("Lettuce", playerCarry)),
            new RadialMenuOption("Get Onion", null, () => SpawnIngredient("Onion", playerCarry)),
            new RadialMenuOption("Get Cheese", null, () => SpawnIngredient("Cheese", playerCarry)),
            new RadialMenuOption("Get Bread", null, () => SpawnIngredient("Bread", playerCarry))
        };
    }

    private void SpawnIngredient(string type, PlayerCarry playerCarry)
    {
        Vector3 pos = spawnPoint != null ? spawnPoint.position + Vector3.up * 0.3f : transform.position + transform.forward * 1.5f + Vector3.up;
        Carriable spawnedItem = null;

        switch (type)
        {
            case "Tomato": spawnedItem = CreateItem("Tomato", pos, 0.3f, PrimitiveType.Sphere, Color.red); break;
            case "Lettuce": spawnedItem = CreateItem("Lettuce", pos, 0.3f, PrimitiveType.Sphere, Color.green); break;
            case "Onion": spawnedItem = CreateItem("Onion", pos, 0.3f, PrimitiveType.Sphere, new Color(0.95f, 0.9f, 0.7f)); break;
            case "Cheese": spawnedItem = CreateItem("Cheese", pos, 0.25f, PrimitiveType.Cube, new Color(1f, 0.85f, 0.2f)); break;
            case "Bread": spawnedItem = CreateItem("Bread", pos, 0.28f, PrimitiveType.Cube, new Color(0.85f, 0.65f, 0.35f)); break;
        }

        if (spawnedItem != null && playerCarry != null)
        {
            // Drop current item if the player is already holding something to avoid overriding or getting stuck
            if (playerCarry.HeldItem != null)
            {
                playerCarry.ForceDrop();
            }

            playerCarry.DoPickup(spawnedItem);
        }
    }

    private Carriable CreateItem(string itemName, Vector3 pos, float uniformScale, PrimitiveType shape, Color color)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = itemName;
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * uniformScale;
        go.GetComponent<MeshRenderer>().material.color = color;
        
        // Add physics so it sits on the counter
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        var carriable = go.AddComponent<Carriable>();

        return carriable;
    }
}
