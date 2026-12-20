using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    public enum StreetHazardKind
    {
        FireHydrant = 0,     // Ruptures into a water geyser that launches nearby enemies sky-high!
        ElectricPowerBox = 1,// Discharges high-voltage shock ring that stuns & builds massive poise on enemies!
        ParkedScooter = 2    // Kickable rocket moped that bowls straight across the street through a crowd!
    }

    /// <summary>
    /// Interactive Chapter 1 street combat hazards that turn the stage into a tactical playground!
    /// </summary>
    public sealed class StreetHazard2D : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<StreetHazard2D> AllHazards =
            new System.Collections.Generic.List<StreetHazard2D>();

        public StreetHazardKind kind;
        public SpriteRenderer mainRenderer;
        public Sprite secondaryEffectSprite; // Water geyser sprite for FireHydrant
        public Sprite ringSprite;

        public bool IsTriggered { get; private set; }
        public static int TotalHazardActivations { get; private set; }

        private Vector3 _initialPosition;
        private Sprite _initialSprite;
        private float _activeTimer;
        private float _tickTimer;
        private int _scooterDir = 1;
        private readonly System.Collections.Generic.HashSet<EnemyActor2D> _scooterVictims =
            new System.Collections.Generic.HashSet<EnemyActor2D>();

        private void Awake()
        {
            _initialPosition = transform.position;
            if (mainRenderer == null) mainRenderer = GetComponent<SpriteRenderer>();
            if (mainRenderer != null) _initialSprite = mainRenderer.sprite;
        }

        private void OnEnable()
        {
            if (!AllHazards.Contains(this)) AllHazards.Add(this);
        }

        private void OnDisable()
        {
            AllHazards.Remove(this);
        }

        public void ResetForNewRun()
        {
            IsTriggered = false;
            _activeTimer = 0f;
            _scooterVictims.Clear();
            transform.position = _initialPosition;
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, 1f);
            if (mainRenderer != null && _initialSprite != null)
            {
                mainRenderer.sprite = _initialSprite;
                mainRenderer.color = Color.white;
            }
            gameObject.SetActive(true);
        }

        public static int TriggerHazardsNear(Vector3 strikePos, float radius, int hitDir)
        {
            int count = 0;
            for (int i = AllHazards.Count - 1; i >= 0; i--)
            {
                var h = AllHazards[i];
                if (h == null || h.IsTriggered || !h.gameObject.activeInHierarchy) continue;
                if (Vector2.Distance(strikePos, h.transform.position + Vector3.up * 0.7f) <= radius)
                {
                    h.Activate(hitDir);
                    count++;
                }
            }
            return count;
        }

        public void Activate(int hitDir)
        {
            if (IsTriggered) return;
            IsTriggered = true;
            _scooterVictims.Clear();
            TotalHazardActivations++;

            switch (kind)
            {
                case StreetHazardKind.FireHydrant:
                    _activeTimer = 2.6f;
                    _tickTimer = 0f;
                    if (mainRenderer != null && secondaryEffectSprite != null)
                        mainRenderer.sprite = secondaryEffectSprite;
                    AudioDirector.Instance?.Play(SfxId.ShieldBreak);
                    GameFeelDirector.Instance?.TriggerShake(0.20f, 0.18f);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_hydrant"), new Color(0.38f, 0.88f, 1f));
                    break;

                case StreetHazardKind.ElectricPowerBox:
                    _activeTimer = 0.45f;
                    AudioDirector.Instance?.Play(SfxId.ParryClang);
                    GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopHeavy);
                    GameFeelDirector.Instance?.TriggerShake(0.24f, 0.22f);
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.0f, new Color(0.35f, 0.92f, 1f, 0.88f), 3.6f, 0.28f);
                    GameFeelDirector.Instance?.EmitElectricBurst(transform.position + Vector3.up * 1.0f, new Color(0.38f, 0.94f, 1f, 1f), 18);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_powerbox"), new Color(0.45f, 0.95f, 1f));

                    // Shock & stun all nearby enemies immediately!
                    for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                    {
                        var e = EnemyActor2D.ActiveEnemies[i];
                        if (e == null || e.IsDead) continue;
                        if (Vector2.Distance(e.transform.position, transform.position) <= 4.0f)
                        {
                            e.ApplyLaunchAndHit(34f, 58f, new Vector2(0f, 3.5f), breaksShield: true, pinDuration: 1.8f);
                        }
                    }
                    break;

                case StreetHazardKind.ParkedScooter:
                    _scooterDir = hitDir >= 0 ? 1 : -1;
                    _activeTimer = 1.6f;
                    Vector3 sc = transform.localScale;
                    sc.x = Mathf.Abs(sc.x) * _scooterDir;
                    transform.localScale = sc;
                    AudioDirector.Instance?.Play(SfxId.HitFleshHeavy);
                    GameFeelDirector.Instance?.TriggerHitstop(CombatTuning.HitstopHeavy);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_scooter"), new Color(1f, 0.82f, 0.25f));
                    break;
            }
        }

        private void Update()
        {
            if (!IsTriggered) return;
            float dt = Time.deltaTime;
            _activeTimer -= dt;

            if (kind == StreetHazardKind.FireHydrant)
            {
                _tickTimer -= dt;
                if (_tickTimer <= 0f)
                {
                    _tickTimer = 0.42f;
                    GameFeelDirector.Instance?.EmitDustPuff(transform.position + Vector3.up * 0.65f, 5, new Color(0.70f, 0.92f, 1f, 0.62f));
                    GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.2f, new Color(0.45f, 0.88f, 1f, 0.60f), 1.9f, 0.20f, flatGround: true);
                    for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                    {
                        var e = EnemyActor2D.ActiveEnemies[i];
                        if (e == null || e.IsDead) continue;
                        if (Mathf.Abs(e.transform.position.x - transform.position.x) <= 1.85f &&
                            Mathf.Abs(e.transform.position.y - transform.position.y) <= 2.4f)
                        {
                            e.ApplyLaunchAndHit(18f, 26f, new Vector2(Random.Range(-1.2f, 1.2f), 11.2f), breaksShield: true);
                        }
                    }
                }
                if (_activeTimer <= 0f)
                    gameObject.SetActive(false);
            }
            else if (kind == StreetHazardKind.ParkedScooter)
            {
                transform.position += Vector3.right * (_scooterDir * 14.5f * dt);
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var e = EnemyActor2D.ActiveEnemies[i];
                    if (e == null || e.IsDead) continue;
                    if (Mathf.Abs(e.transform.position.x - transform.position.x) <= 1.15f &&
                        Mathf.Abs(e.transform.position.y - transform.position.y) <= 1.4f)
                    {
                        if (_scooterVictims.Contains(e)) continue;
                        _scooterVictims.Add(e);
                        e.ApplyLaunchAndHit(42f, 48f, new Vector2(_scooterDir * 12.5f, 6.8f), breaksShield: true, startBowling: true);
                        GameFeelDirector.Instance?.EmitDirectionalSparks(transform.position + Vector3.up * 0.65f, _scooterDir, new Color(1f, 0.82f, 0.28f, 1f), 12);
                        GameFeelDirector.Instance?.TriggerShake(0.18f, 0.14f);
                    }
                }
                if (_activeTimer <= 0f)
                    gameObject.SetActive(false);
            }
            else if (kind == StreetHazardKind.ElectricPowerBox)
            {
                if (mainRenderer != null)
                    mainRenderer.color = new Color(0.55f, 0.58f, 0.65f, 0.85f);
            }
        }
    }
}
