using UnityEngine;

// Cinemachine の Tracking Target（3.x）/ Follow（2.x）に、この Transform を設定する。
// 通常は Player と同じ位置。解放演出中だけ、MapUnlockSequence が位置を動かす。
// Cinemachine のパッケージ固有 API に依存しないため、名前空間の切替は不要。
[DefaultExecutionOrder(-150)]
[DisallowMultipleComponent]
public class MapCameraTarget : MonoBehaviour
{
    [Tooltip("これまで Cinemachine の Tracking Target / Follow に設定していた、主人公側の Transform。")]
    [SerializeField] private Transform player;

    private bool overridden;

    public bool IsConfigured => player != null && player != transform && !player.IsChildOf(transform);
    public Vector3 PlayerPosition => player != null ? player.position : transform.position;

    private void OnEnable()
    {
        overridden = false;
        if (!IsConfigured)
        {
            Debug.LogError("MapCameraTarget: Player に元の追従先を設定してください。Player をこのオブジェクトの子にしないでください。", this);
            return;
        }
        SyncToPlayer();
    }

    private void LateUpdate()
    {
        // MapMover の Update / コルーチンで位置が変わった後、Cinemachine より先に同期する。
        if (!overridden) SyncToPlayer();
    }

    public bool BeginOverride()
    {
        if (overridden || !IsConfigured) return false;
        SyncToPlayer();
        overridden = true;
        return true;
    }

    public void SetOverridePosition(Vector3 worldPosition)
    {
        if (overridden) transform.position = worldPosition;
    }

    public void EndOverride()
    {
        overridden = false;
        SyncToPlayer();
    }

    private void SyncToPlayer()
    {
        if (!IsConfigured) return;
        transform.SetPositionAndRotation(player.position, player.rotation);
    }
}
