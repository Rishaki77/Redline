using UnityEngine;
using UnityEngine.InputSystem;

public class RaycastTest : MonoBehaviour
{
    public float distance = 3f;

    void Update()
    {
        Debug.DrawRay(transform.position, transform.forward * distance, Color.red);

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            RaycastHit hit;

            if (Physics.Raycast(transform.position, transform.forward, out hit, distance))
            {
                Debug.Log("Ambil: " + hit.collider.name);
            }
        }
    }
}