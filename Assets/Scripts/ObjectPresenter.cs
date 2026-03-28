using UnityEngine;

public class ObjectPresenter : MonoBehaviour
{
    [Tooltip("Gradi al secondo di rotazione sull'asse Y")]
    public float rotationSpeed = 40f;

    void Update()
    {
        if (GameController.I != null &&
            GameController.I.State == GameController.GameState.Reveal)
        {
            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
