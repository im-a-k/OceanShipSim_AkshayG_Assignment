using UnityEngine;

public class MinimapIcon : MonoBehaviour
{
    [Header("Icon Settings")]
    [Tooltip("Drag a simple 2D Sprite here (Circle or Arrow).")]
    public Sprite iconSprite;
    public Color iconColor = Color.red;
    public float iconSize = 15f;

    private GameObject iconObject;

    void Start()
    {
        CreateIcon();
    }

    void CreateIcon()
    {
        // 1. Create the icon object
        iconObject = new GameObject(this.name + "_MiniIcon");
        
        // 2. Parent it to the ship so it moves with it
        iconObject.transform.SetParent(this.transform);
        
        // 3. Position it high above the ship to avoid clipping
        iconObject.transform.localPosition = new Vector3(0, 50, 0);
        
        // 4. Rotate it to face up (flat for the top-down camera)
        iconObject.transform.localRotation = Quaternion.Euler(90, 0, 0);
        iconObject.transform.localScale = Vector3.one * iconSize;

        // 5. Add Sprite Renderer
        SpriteRenderer sr = iconObject.AddComponent<SpriteRenderer>();
        sr.sprite = iconSprite;
        sr.color = iconColor;

        // 6. ASSIGN TO "MINIMAP" LAYER (Crucial Step)
        // We will set this layer ID manually. Usually, Layer 10-20 are empty.
        // Let's assume Layer 10 is "Minimap".
        int minimapLayer = LayerMask.NameToLayer("Minimap");
        if (minimapLayer == -1)
        {
            Debug.LogWarning("Please create a Layer named 'Minimap' in Unity!");
        }
        else
        {
            iconObject.layer = minimapLayer;
        }
    }
}