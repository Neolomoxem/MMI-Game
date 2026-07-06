using UnityEngine;

public class ChessPieceHoverAnim : MonoBehaviour
{
    public float targetY;
    public float originalY;
    public float speed = 15f;

    void Update()
    {
        Vector3 pos = transform.position;
        pos.y = Mathf.Lerp(pos.y, targetY, Time.deltaTime * speed);
        transform.position = pos;
        
        if (Mathf.Abs(pos.y - originalY) < 0.005f && targetY == originalY)
        {
            pos.y = originalY;
            transform.position = pos;
            Destroy(this); // cleanup when it reaches the bottom
        }
    }
}
