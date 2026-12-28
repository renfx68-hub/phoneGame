using UnityEngine;

namespace PhoneGame
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public float moveSpeed = 6f;
        public float jumpHeight = 1.4f;
        public float gravity = -22f;
        public float attackInterval = 0.45f;
        public float interactRange = 3.5f;

        /// <summary>Set by the virtual joystick every frame.</summary>
        public Vector2 MoveInput { get; set; }
        /// <summary>Set by the on-screen attack button every frame.</summary>
        public bool AttackHeld { get; set; }
        /// <summary>True while a UI panel is open.</summary>
        public bool InputLocked { get; set; }
        public NPC NearestNPC { get; private set; }

        CharacterController cc;
        CharacterVisual visual;
        PlayerStats stats;
        Transform cam;
        Vector3 velocity;
        bool jumpQueued;
        float attackCooldown;

        public static PlayerController Create(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.5f;
            cc.skinWidth = 0.05f;
            go.AddComponent<PlayerStats>();
            var pc = go.AddComponent<PlayerController>();
            pc.visual = CharacterVisual.Build(go.transform, "player",
                new Color(0.2f, 0.45f, 0.85f), new Color(0.22f, 0.22f, 0.3f), new Color(1f, 0.84f, 0.7f), new Color(0.25f, 0.15f, 0.1f));
            return pc;
        }

        void Awake()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            stats = GetComponent<PlayerStats>();
        }

        void Start()
        {
            GameEvents.InventoryChanged += RefreshWeapon;
            RefreshWeapon();
        }

        void OnDestroy()
        {
            GameEvents.InventoryChanged -= RefreshWeapon;
            if (Instance == this) Instance = null;
        }

        public void SetCamera(Transform camera) => cam = camera;

        void RefreshWeapon()
        {
            if (GameManager.Instance == null || visual == null) return;
            var w = GameManager.Instance.Inventory.BestWeapon();
            visual.SetWeapon(w != null ? w.id : ItemId.None);
        }

        public void QueueJump() => jumpQueued = true;

        public void Teleport(Vector3 pos)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            velocity = Vector3.zero;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 input = Vector2.ClampMagnitude(MoveInput + InputShim.KeyboardMove(), 1f);
            if (InputShim.JumpDown()) jumpQueued = true;
            bool attack = AttackHeld || InputShim.AttackHeld();
            if (InputShim.InteractDown()) TryInteract();

            bool locked = InputLocked || (stats != null && stats.IsDead);
            if (locked)
            {
                input = Vector2.zero;
                attack = false;
                jumpQueued = false;
            }

            Vector3 fwd = cam != null ? cam.forward : Vector3.forward;
            Vector3 right = cam != null ? cam.right : Vector3.right;
            fwd.y = 0; right.y = 0;
            fwd.Normalize(); right.Normalize();
            Vector3 move = fwd * input.y + right * input.x;

            bool inWater = transform.position.y < TerrainSampler.WaterLevel - 0.9f;
            float speed = moveSpeed * (inWater ? 0.55f : 1f);
            if (move.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 12f * dt);

            if (cc.isGrounded && velocity.y < 0f) velocity.y = -2f;
            if (jumpQueued && (cc.isGrounded || inWater))
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpQueued = false;

            if (inWater) velocity.y = Mathf.MoveTowards(velocity.y, 2.5f, 30f * dt);
            else velocity.y += gravity * dt;

            cc.Move((move * speed + Vector3.up * velocity.y) * dt);

            // Safety net: never fall through the terrain.
            float ground = TerrainSampler.Height(transform.position.x, transform.position.z);
            if (transform.position.y < ground - 3f)
                Teleport(new Vector3(transform.position.x, ground + 1f, transform.position.z));

            attackCooldown -= dt;
            if (attack && attackCooldown <= 0f) DoAttack();

            UpdateNearestNPC();
            visual.Animate(new Vector2(cc.velocity.x, cc.velocity.z).magnitude, dt);
        }

        void DoAttack()
        {
            attackCooldown = attackInterval;
            visual.PlayAttack();

            Vector3 pos = transform.position;
            IHittable best = null;
            Vector3 bestPos = Vector3.zero;
            float bestDist = float.MaxValue;

            foreach (var e in Enemy.All)
            {
                if (!e.IsAlive) continue;
                float d = Vector3.Distance(e.transform.position, pos);
                if (d < 3.2f && d < bestDist) { best = e; bestDist = d; bestPos = e.transform.position; }
            }

            if (best == null)
            {
                foreach (var col in Physics.OverlapSphere(pos + Vector3.up * 0.8f, 2.6f))
                {
                    var node = col.GetComponentInParent<ResourceNode>();
                    if (node == null || !node.IsAlive) continue;
                    Vector3 np = node.transform.position;
                    float d = Vector2.Distance(new Vector2(np.x, np.z), new Vector2(pos.x, pos.z));
                    if (d < bestDist) { best = node; bestDist = d; bestPos = np; }
                }
            }

            if (best == null) return;
            Vector3 dir = bestPos - pos;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            best.OnHit(stats.AttackDamage, pos);
        }

        void UpdateNearestNPC()
        {
            NearestNPC = null;
            float best = interactRange;
            foreach (var n in NPC.All)
            {
                float d = Vector3.Distance(n.transform.position, transform.position);
                if (d < best) { best = d; NearestNPC = n; }
            }
        }

        public void TryInteract()
        {
            if (InputLocked || NearestNPC == null || UIManager.Instance == null) return;
            UIManager.Instance.OpenDialog(NearestNPC);
        }
    }
}
