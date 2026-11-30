using UnityEngine;
using UnityEngine.InputSystem;

public class UIMenuGameplay : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private GameObject menuUI;
    [SerializeField] private KontrolPemain kontrolPemain;

    private bool menuTerbuka;

    void Start()
    {
        if (menuUI == null)
        {
            Debug.LogError("Menu UI belum diisi pada UIMenuGameplay.", this);
            enabled = false;
            return;
        }

        AturMenu(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            AturMenu(!menuTerbuka);
        }
    }

    private void AturMenu(bool buka)
    {
        menuTerbuka = buka;
        menuUI.SetActive(menuTerbuka);

        if (kontrolPemain != null)
        {
            kontrolPemain.bisaBergerak = !menuTerbuka;
        }

        Cursor.lockState = menuTerbuka ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = menuTerbuka;
    }
}
