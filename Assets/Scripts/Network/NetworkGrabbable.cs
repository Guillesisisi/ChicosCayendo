using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NetworkGrabbable : NetworkBehaviour
{
    [Header("Aviso (canvas de espacio de mundo)")]
    public GameObject promptRoot;          
    public float promptDistance = 2.5f;

    [Header("Posición al ser cogido")]
    public Vector3 heldLocalPosition = new Vector3(0f, 0f, 1f);

    private Rigidbody rb;
    private Collider[] cols;
    private NetworkVariable<bool> isHeld = new NetworkVariable<bool>(false);

    public bool IsHeld => isHeld.Value;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        cols = GetComponentsInChildren<Collider>();
    }

    public override void OnNetworkSpawn()
    {
        rb.isKinematic = !IsServer;
        isHeld.OnValueChanged += OnHeldChanged;
        SetCollidersEnabled(!isHeld.Value);

        if (promptRoot != null) promptRoot.SetActive(false);
    }

    public override void OnNetworkDespawn()
    {
        isHeld.OnValueChanged -= OnHeldChanged;
    }

    private void OnHeldChanged(bool previous, bool current)
    {
      
        SetCollidersEnabled(!current);
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (var c in cols)
            c.enabled = enabled;
    }

   

    private void Update()
    {
        if (!IsSpawned || promptRoot == null) return;

        var local = NetworkManager.Singleton.LocalClient?.PlayerObject;
        bool show = !isHeld.Value
                    && local != null
                    && (local.transform.position - transform.position).sqrMagnitude
                       <= promptDistance * promptDistance;

        if (promptRoot.activeSelf != show)
            promptRoot.SetActive(show);

        
        if (show && Camera.main != null)
            promptRoot.transform.rotation = Camera.main.transform.rotation;
    }

    

    public bool ServerGrab(NetworkObject holder)
    {
        if (!IsServer || isHeld.Value) return false;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

       
        if (!NetworkObject.TrySetParent(holder, false)) return false;

        isHeld.Value = true;
        rb.isKinematic = true;

        transform.localPosition = heldLocalPosition;   // (0,0,1)
        transform.localRotation = Quaternion.identity;
        return true;
    }

    public void ServerRelease(Vector3 impulse)
    {
        if (!IsServer || !isHeld.Value) return;

        NetworkObject.TryRemoveParent(true);
        isHeld.Value = false;
        rb.isKinematic = false;

        if (impulse != Vector3.zero)
            rb.AddForce(impulse, ForceMode.Impulse);
    }
}