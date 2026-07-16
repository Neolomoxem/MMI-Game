using UnityEngine;

public class ChessPieceMoveAnim : MonoBehaviour
{
    private Vector3 startPosition;
    private Vector3 targetPosition;
    private Collider pieceCollider;
    private float elapsed;
    private float duration = 0.35f;
    private float liftHeight = 0.35f;

    public void Begin(Vector3 destination, float moveDuration, float moveLiftHeight)
    {
        startPosition = transform.position;
        targetPosition = destination;
        duration = Mathf.Max(0.01f, moveDuration);
        liftHeight = Mathf.Max(0f, moveLiftHeight);
        elapsed = 0f;

        pieceCollider = GetComponent<Collider>();
        if (pieceCollider != null)
            pieceCollider.enabled = false;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float eased = t * t * (3f - 2f * t);
        Vector3 position = Vector3.Lerp(startPosition, targetPosition, eased);
        position.y += Mathf.Sin(t * Mathf.PI) * liftHeight;
        transform.position = position;

        if (t < 1f)
            return;

        transform.position = targetPosition;
        RestoreCollider();
        Destroy(this);
    }

    private void OnDestroy()
    {
        RestoreCollider();
    }

    private void RestoreCollider()
    {
        if (pieceCollider != null)
            pieceCollider.enabled = true;
    }
}
