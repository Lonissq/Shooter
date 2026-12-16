using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class WeaponAim : NetworkBehaviour
{
    public Transform playerVisual; 
    public Transform weapon;       

    public Sprite[] directionSprites; 
    private SpriteRenderer playerRenderer;

    private NetworkVariable<float> netAngle = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private NetworkVariable<bool> netWeaponFlip = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private NetworkVariable<int> netDirectionIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    void Start()
    {
        if (playerVisual != null) playerRenderer = playerVisual.GetComponent<SpriteRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        netAngle.OnValueChanged += (oldVal, newVal) => ApplyWeaponRotation(newVal, netWeaponFlip.Value);
        netWeaponFlip.OnValueChanged += (oldVal, newVal) => ApplyWeaponRotation(netAngle.Value, newVal);
        netDirectionIndex.OnValueChanged += OnDirectionChanged;

        ApplyWeaponRotation(netAngle.Value, netWeaponFlip.Value);
        OnDirectionChanged(0, netDirectionIndex.Value);
    }

    void Update()
    {
        if (!IsOwner) return;
        if (PauseMenuUI.IsGamePaused) return;

        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 lookDir = mousePos - transform.position;
        float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg;

        bool weaponFlip = (angle > 90f || angle < -90f);
        
        if (Mathf.Abs(netAngle.Value - angle) > 0.5f) netAngle.Value = angle;
        if (netWeaponFlip.Value != weaponFlip) netWeaponFlip.Value = weaponFlip;

        ApplyWeaponRotation(angle, weaponFlip);

        int dirIndex = GetDirectionIndex(angle);
        if (netDirectionIndex.Value != dirIndex)
        {
            netDirectionIndex.Value = dirIndex;
            OnDirectionChanged(netDirectionIndex.Value, dirIndex);
        }
    }

    void ApplyWeaponRotation(float angle, bool flip)
    {
        if (weapon != null)
        {
            weapon.rotation = Quaternion.Euler(0, 0, angle);
            Vector3 weaponScale = weapon.localScale;
            weaponScale.y = flip ? -Mathf.Abs(weaponScale.y) : Mathf.Abs(weaponScale.y);
            weapon.localScale = weaponScale;
        }
    }

    int GetDirectionIndex(float angle)
    {
        if (angle < 0) angle += 360;
        return Mathf.RoundToInt(angle / 45f) % 8;
    }

    void OnDirectionChanged(int oldVal, int newVal)
    {
        if (playerRenderer != null && directionSprites.Length == 8)
        {
            playerRenderer.sprite = directionSprites[newVal];
        }
    }
}
