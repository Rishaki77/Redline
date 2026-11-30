using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class KontrolPemain : MonoBehaviour
{
    [Header("Kecepatan Gerak")]
    public   float kecepatanJalan = 7.5f;
    public float gravitasi = 20.0f;

    [Header("Kamera & Pandangan")]
    public Camera kameraPemain;
    public float kecepatanLihat = 2.0f;
    public float batasLihatAtasBawah = 45.0f;

    [HideInInspector]
    public bool bisaBergerak = true;

    private bool isInspecting;

    private CharacterController kontrolKarakter;
    private Vector3 arahGerak = Vector3.zero;
    private float putaranVertikal = 0f;

    void Start()
    {
        kontrolKarakter = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        AturGerakan();
        AturPandanganMouse();
    }

    void AturGerakan()
    {
        Vector3 arahDepan = transform.TransformDirection(Vector3.forward);
        Vector3 arahKanan = transform.TransformDirection(Vector3.right);

        float inputMaju = 0f;
        float inputSamping = 0f;

        if (bisaBergerak && Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) inputMaju += 1f;
            if (Keyboard.current.sKey.isPressed) inputMaju -= 1f;
            if (Keyboard.current.dKey.isPressed) inputSamping += 1f;
            if (Keyboard.current.aKey.isPressed) inputSamping -= 1f;
        }

        Vector2 inputVector = new Vector2(inputSamping, inputMaju);
        if (inputVector.sqrMagnitude > 1f)
        {
            inputVector.Normalize();
        }

        float kecepatanMaju = inputVector.y * kecepatanJalan;
        float kecepatanSamping = inputVector.x * kecepatanJalan;

        float kecepatanVertikal = arahGerak.y;

        arahGerak = (arahDepan * kecepatanMaju) + (arahKanan * kecepatanSamping);
        arahGerak.y = kecepatanVertikal;

        if (!kontrolKarakter.isGrounded)
        {
            arahGerak.y -= gravitasi * Time.deltaTime;
        }
        else
        {
            arahGerak.y = -1f;
        }

        kontrolKarakter.Move(arahGerak * Time.deltaTime);
    }

    void AturPandanganMouse()
    {
        if (!bisaBergerak || isInspecting || Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        putaranVertikal += -mouseDelta.y * kecepatanLihat * 0.01f;
        putaranVertikal = Mathf.Clamp(putaranVertikal, -batasLihatAtasBawah, batasLihatAtasBawah);

        if (kameraPemain != null)
        {
            kameraPemain.transform.localRotation = Quaternion.Euler(putaranVertikal, 0, 0);
        }

        transform.rotation *= Quaternion.Euler(0, mouseDelta.x * kecepatanLihat * 0.01f, 0);
    }

    public void SetInspecting(bool inspecting)
    {
        isInspecting = inspecting;
    }
}