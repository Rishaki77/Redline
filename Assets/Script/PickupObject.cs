using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PickupObject : MonoBehaviour
{
    private Rigidbody objectRigidbody;
    private Transform originalParent;

    public bool IsHeld { get; private set; }

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        originalParent = transform.parent;
    }

    public void PickUp(Transform holdPoint)
    {
        if (holdPoint == null || IsHeld)
        {
            return;
        }

        IsHeld = true;
        objectRigidbody.isKinematic = true;
        objectRigidbody.useGravity = false;
        objectRigidbody.linearVelocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;

        transform.SetParent(holdPoint, true);
        transform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);
    }

    public void Drop()
    {
        if (!IsHeld)
        {
            return;
        }

        IsHeld = false;
        transform.SetParent(originalParent, true);
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = true;
    }
}
