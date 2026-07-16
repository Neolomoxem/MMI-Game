using UnityEngine;

public class ChessPieceBoardPosition : MonoBehaviour
{
    public int X;
    public int Z;

    public void Set(int x, int z)
    {
        X = x;
        Z = z;
    }
}
