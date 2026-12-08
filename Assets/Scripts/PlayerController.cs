using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 1인칭 이동 + E키 상호작용. 호스트는 병원, 클라이언트는 놀이공원에서 시작한다.
/// 두 플레이어는 서로 다른 맵에 있으므로 위치 동기화는 하지 않는다 (퍼즐 상태만 동기화).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : NetworkBehaviour
{
    public enum Role { Hospital, Park }
    public static Role LocalRole { get; private set; }
    public static bool LocalSpawned { get; private set; }
    public static string CurrentZoneId { get; private set; } = "";
    public static string CurrentZoneName { get; private set; } = "";

    [SerializeField] Camera cam;
    [SerializeField] float moveSpeed = 4f;
    [SerializeField] float lookSensitivity = 2f;
    [SerializeField] float interactDistance = 3f;

    CharacterController cc;
    float pitch;
    float yVelocity;

    public override void OnNetworkSpawn()
    {
        cc = GetComponent<CharacterController>();

        // 역할에 맞는 캐릭터(A: 환자, B: 아이)만 켠다
        bool hospitalOwner = OwnerClientId == NetworkManager.ServerClientId;
        var bodyRoot = transform.Find("Body");
        if (bodyRoot != null)
        {
            var a = bodyRoot.Find("Avatar_A"); var b = bodyRoot.Find("Avatar_B");
            if (a != null) a.gameObject.SetActive(hospitalOwner);
            if (b != null) b.gameObject.SetActive(!hospitalOwner);
        }

        if (!IsOwner)
        {
            cam.gameObject.SetActive(false);
            return;   // 상대 캐릭터는 가까이 있을 때만 보인다 (LateUpdate)
        }

        LocalRole = OwnerClientId == NetworkManager.ServerClientId ? Role.Hospital : Role.Park;
        LocalSpawned = true;
        var spawn = GameObject.Find(LocalRole == Role.Hospital ? "SpawnHospital" : "SpawnPark");

        cc.enabled = false;
        if (spawn != null)
            transform.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
        cc.enabled = true;

        cam.gameObject.SetActive(true);
        var lobbyCam = GameObject.Find("LobbyCamera");
        if (lobbyCam != null) lobbyCam.SetActive(false);

        GameHUD.Instance.ShowToast(
            LocalRole == Role.Hospital ? "당신은 폐병원에서 깨어났다." : "당신은 폐놀이공원에서 깨어났다.", 3f);
        if (bodyRoot != null) foreach (var r in bodyRoot.GetComponentsInChildren<Renderer>(true)) r.enabled = false;   // 내 몸은 1인칭에서 숨김
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            LocalSpawned = false;
            CurrentZoneId = CurrentZoneName = "";
        }
    }

    void UpdateZone()
    {
        var z = Zone.At(transform.position + Vector3.up);
        string id = z != null ? z.id : "";
        if (id == CurrentZoneId) return;
        CurrentZoneId = id;
        CurrentZoneName = z != null ? z.displayName : "";
    }

    /// <summary>자동 테스트/스크린샷용: 플레이어를 옮기고 특정 지점을 바라보게 한다.</summary>
    public void DebugAim(Vector3 feetPos, Vector3 lookAt)
    {
        cc.enabled = false;
        transform.position = feetPos;
        var dir = lookAt - (feetPos + Vector3.up * 1.6f);
        transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
        pitch = -Mathf.Asin(Mathf.Clamp(dir.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        yVelocity = 0f;
        cc.enabled = true;
        UpdateZone();
    }

    float remoteCheck;
    bool? remoteShown;

    void LateUpdate()
    {
        if (!IsSpawned || IsOwner) return;
        if (Time.unscaledTime < remoteCheck) return;
        remoteCheck = Time.unscaledTime + 0.2f;

        // 상대는 보통 다른 맵(약 100m 밖)에 있다. 가까이 있을 때만 그린다 (엔딩 합류 장면).
        var local = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
        bool near = local != null && (local.transform.position - transform.position).sqrMagnitude < 50f * 50f;
        if (remoteShown == near) return;
        remoteShown = near;
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = near;
    }

    bool endingPlaced;

    void PlaceForFinale()
    {
        var from = LocalRole == Role.Hospital ? FinaleSpots.StartA : FinaleSpots.StartB;
        var rot = Quaternion.LookRotation(FinaleSpots.Meet - from, Vector3.up);
        cc.enabled = false;
        var nt = GetComponent<Unity.Netcode.Components.NetworkTransform>();
        if (nt != null) nt.Teleport(from, rot, transform.localScale);
        else transform.SetPositionAndRotation(from, rot);
        pitch = 0f;
        cam.transform.localRotation = Quaternion.identity;
        yVelocity = 0f;
        cc.enabled = true;
        GameHUD.Instance.CloseModal();
    }

    /// <summary>자동 테스트용: 일반 이동과 같은 방식(CharacterController)으로 한 프레임 걷는다.</summary>
    public void DebugStep(Vector3 horizontalDir, float speed)
    {
        if (horizontalDir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(new Vector3(horizontalDir.x, 0, horizontalDir.z), Vector3.up);
        var move = horizontalDir.normalized * speed;
        if (cc.isGrounded && yVelocity < 0f) yVelocity = -1f;
        yVelocity += Physics.gravity.y * Time.deltaTime;
        move.y = yVelocity;
        cc.Move(move * Time.deltaTime);
    }

    void Update()
    {
        if (!IsSpawned || !IsOwner) return;

        var pmEnd = PuzzleManager.Instance;
        if (!endingPlaced && pmEnd != null && pmEnd.Ready && pmEnd.EndingStage.Value >= 1)
        {
            endingPlaced = true;
            PlaceForFinale();
        }

        UpdateZone();
        var hud = GameHUD.Instance;
        hud.Prompt = string.Empty;
        if (hud.ModalOpen) return;

        Look();
        Move();
        HandleInteraction(hud);
    }

    void Look()
    {
        float mx = Input.GetAxis("Mouse X") * lookSensitivity;
        float my = Input.GetAxis("Mouse Y") * lookSensitivity;
        transform.Rotate(0f, mx, 0f);
        pitch = Mathf.Clamp(pitch - my, -80f, 80f);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Move()
    {
        var input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        UpdateSit();
        var move = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * (sitting ? moveSpeed * 0.45f : moveSpeed);

        if (cc.isGrounded && yVelocity < 0f) yVelocity = -1f;
        if (cc.isGrounded && !sitting && Input.GetKeyDown(KeyCode.Space)) yVelocity = jumpSpeed;
        yVelocity += Physics.gravity.y * Time.deltaTime;
        move.y = yVelocity;

        cc.Move(move * Time.deltaTime);
    }

    [SerializeField] float jumpSpeed = 4.2f;
    bool sitting, sitInit;
    float standHeight, standCamY;
    Vector3 standCenter;

    /// <summary>C 키: 앉기/일어서기. 앉으면 시야와 충돌 높이가 낮아지고 느리게 움직인다.</summary>
    void UpdateSit()
    {
        if (!sitInit)
        {
            sitInit = true;
            standHeight = cc.height; standCenter = cc.center; standCamY = cam.transform.localPosition.y;
        }
        if (Input.GetKeyDown(KeyCode.C))
        {
            if (!sitting) sitting = true;
            else if (!Physics.Raycast(transform.position + Vector3.up * (standHeight * 0.6f), Vector3.up, standHeight * 0.45f, ~0, QueryTriggerInteraction.Ignore))
                sitting = false;   // 머리 위가 막혀 있으면 못 일어선다
        }
        float h = sitting ? standHeight * 0.6f : standHeight;
        cc.height = Mathf.Lerp(cc.height, h, 12f * Time.deltaTime);
        cc.center = new Vector3(standCenter.x, standCenter.y - (standHeight - cc.height) / 2f, standCenter.z);
        var cp = cam.transform.localPosition;
        float camY = sitting ? standCamY - standHeight * 0.4f : standCamY;
        cp.y = Mathf.Lerp(cp.y, camY, 12f * Time.deltaTime);
        cam.transform.localPosition = cp;
    }

    void HandleInteraction(GameHUD hud)
    {
        var ray = new Ray(cam.transform.position, cam.transform.forward);
        if (!Physics.Raycast(ray, out var hit, interactDistance, ~0, QueryTriggerInteraction.Ignore)) return;

        var target = hit.collider.GetComponentInParent<Interactable>();
        if (target == null) return;

        hud.Prompt = $"[E] {target.Prompt}";
        if (Input.GetKeyDown(KeyCode.E)) { GameAudio.Click(); target.Interact(this); }
    }
}
