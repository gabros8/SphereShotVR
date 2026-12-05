using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace SphereShotVR
{
    [DisallowMultipleComponent]
    public sealed class GameFeedbackAdapter : MonoBehaviour
    {
        private const string ResourcePath = "SphereShotFeedback/";
        private const float ClickCooldown = 0.075f;

        [SerializeField] private Transform shotOrigin;
        [SerializeField] private UnityEvent shotFeedback = new();
        [SerializeField] private UnityEvent stopShotFeedback = new();
        [SerializeField] private UnityEvent uiClickFeedback = new();
#if UNITY_EDITOR
        [SerializeField] private int confirmedClicks;
        [SerializeField] private int confirmedShots;
#endif

        private static GameFeedbackAdapter instance;
        private AudioSource shotSource;
        private AudioSource clickSource;
        private ParticleSystem contactBurst;
        private FeelPlayer shotFeel;
        private FeelPlayer clickFeel;
        private WorldCue impact;
        private WorldCue pocket;
        private WorldCue goal;
        private WorldCue checkpoint;
        private WorldCue golfFall;
        private WorldCue victory;
        private float lastImpact = float.NegativeInfinity;
        private float lastClick = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Install()
        {
            if (instance != null)
                return;

            var prefab = Resources.Load<GameFeedbackAdapter>(ResourcePath + "Feedback");
            if (prefab != null && prefab.gameObject.activeSelf && prefab.enabled)
                Instantiate(prefab);
            else
                new GameObject("Game Feedback").AddComponent<GameFeedbackAdapter>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            if (shotOrigin == null)
            {
                shotOrigin = new GameObject("Shot origin").transform;
                shotOrigin.SetParent(transform, false);
            }

            BallShooter.ShotFired += PlayShot;
            BallShooter.ShotReset += StopWorld;
            CourseRailBounce.Impact += PlayImpact;
            BilliardsRules.TargetPocketed += PlayPocket;
            SceneManager.activeSceneChanged += OnSceneChanged;

            if (!HasBinding(uiClickFeedback))
                PrepareClick();
            if (!HasBinding(shotFeedback))
                PrepareShot();
        }

        private void OnDestroy()
        {
            if (instance != this)
                return;

            BallShooter.ShotFired -= PlayShot;
            BallShooter.ShotReset -= StopWorld;
            CourseRailBounce.Impact -= PlayImpact;
            BilliardsRules.TargetPocketed -= PlayPocket;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            instance = null;
        }

        internal static void ConfirmUiClick()
        {
            Install();
#if UNITY_EDITOR
            instance.confirmedClicks++;
#endif
            instance.PlayClick();
        }

        private void PlayShot(Vector3 position)
        {
#if UNITY_EDITOR
            confirmedShots++;
#endif
            RenderShot(position);
        }

        private void RenderShot(Vector3 position)
        {
            StopShot();
            shotOrigin.position = position;
            if (HasBinding(shotFeedback))
            {
                shotFeedback.Invoke();
                return;
            }

            PrepareShot();
            contactBurst.transform.position = position + Vector3.up * 0.06f;
            if (shotFeel != null)
                shotFeel.Play();
            else
            {
                shotSource.Play();
                contactBurst.Play(false);
            }
        }

        private void PlayClick()
        {
            float now = Time.unscaledTime;
            if (now - lastClick < ClickCooldown)
                return;
            lastClick = now;

            if (HasBinding(uiClickFeedback))
            {
                uiClickFeedback.Invoke();
                return;
            }

            PrepareClick();
            if (clickFeel != null)
                clickFeel.Play();
            else
                clickSource.Play();
        }

        private void PrepareClick()
        {
            if (clickSource != null)
                return;
            clickSource = AddSource(gameObject, "UiClick", 0f, 0.55f);
            clickFeel = FeelPlayer.ForEmitter(gameObject, clickSource);
        }

        private void PrepareShot()
        {
            if (shotSource != null)
                return;

            shotSource = AddSource(shotOrigin.gameObject, "Shot", 1f, 0.72f);
            contactBurst = AddContactBurst(shotOrigin, 6, new Color(0.83f, 0.74f, 0.58f, 0.9f));
            shotFeel = FeelPlayer.ForEmitter(shotOrigin.gameObject, shotSource, contactBurst);
        }

        internal static void ConfirmGolfCheckpoint(Vector3 position)
        {
            Install();
            instance.checkpoint ??= new WorldCue(instance.transform, "UiClick", 0f, 0.46f, 6,
                new Color(0.49f, 0.86f, 0.78f));
            instance.checkpoint.Play(position);
        }

        internal static void ConfirmGolfFall()
        {
            Install();
            instance.golfFall ??= new WorldCue(instance.transform, "Impact", 0f, 0.32f);
            instance.golfFall.Play(Vector3.zero);
        }

        internal static void ConfirmVictory(Vector3? golfGoal)
        {
            Install();
            if (golfGoal.HasValue)
            {
                instance.goal ??= new WorldCue(instance.transform, "Goal", 0f, 0.68f, 12,
                    new Color(0.48f, 0.88f, 0.73f, 0.9f));
                instance.goal.Play(golfGoal.Value + Vector3.up * 0.14f);
                return;
            }

            instance.victory ??= new WorldCue(instance.transform, "Victory", 0f, 0.48f);
            instance.victory.Play(Vector3.zero);
        }

        private void PlayImpact(Vector3 position, float speed)
        {
            float now = Time.unscaledTime;
            if (now - lastImpact < 0.10f)
                return;
            lastImpact = now;
            impact ??= new WorldCue(transform, "Impact", 1f, 0.58f, 3, new Color(0.83f, 0.87f, 0.90f, 0.75f));
            float intensity = Mathf.Lerp(0.24f, 1f, Mathf.InverseLerp(0.8f, 5f, speed));
            impact.Play(position + Vector3.up * 0.035f, intensity, speed >= 2.4f);
        }

        private void PlayPocket(Vector3 position)
        {
            pocket ??= new WorldCue(transform, "Pocket", 1f, 0.63f, 8, new Color(0.90f, 0.69f, 0.31f, 0.9f));
            position.y = 0.04f;
            pocket.Play(position);
        }

        private void OnSceneChanged(Scene previous, Scene next) => StopWorld();

        private void StopWorld()
        {
            StopShot();
            impact?.Stop();
            pocket?.Stop();
            goal?.Stop();
            checkpoint?.Stop();
            golfFall?.Stop();
            victory?.Stop();
            lastImpact = float.NegativeInfinity;
        }

        private void StopShot()
        {
            stopShotFeedback.Invoke();
            shotFeel?.Stop();
            if (shotSource != null)
                shotSource.Stop();
            if (contactBurst != null)
                contactBurst.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static bool HasBinding(UnityEvent feedback)
        {
            for (int i = 0; i < feedback.GetPersistentEventCount(); i++)
            {
                if (feedback.GetPersistentTarget(i) != null &&
                    feedback.GetPersistentListenerState(i) != UnityEventCallState.Off &&
                    !string.IsNullOrEmpty(feedback.GetPersistentMethodName(i)))
                    return true;
            }

            return false;
        }

        private static AudioSource AddSource(GameObject owner, string cue, float spatialBlend, float volume)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.volume = volume;
            source.clip = Resources.Load<AudioClip>(ResourcePath + cue);
            if (source.clip == null)
                Debug.LogError($"Falta el clip de feedback {cue} en Resources/SphereShotFeedback.", owner);
            source.dopplerLevel = 0f;
            source.minDistance = 2f;
            source.maxDistance = 12f;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        private static ParticleSystem AddContactBurst(Transform owner, int count, Color tint)
        {
            var emitter = new GameObject("Contact burst");
            emitter.transform.SetParent(owner, false);
            var particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.46f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.42f, 0.68f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.026f, 0.042f);
            main.startColor = tint;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;
            main.useUnscaledTime = true;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.012f;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            var material = Resources.Load<Material>(ResourcePath + "ContactBurst");
            if (material != null)
                renderer.sharedMaterial = material;
            return particles;
        }

        private sealed class WorldCue
        {
            private readonly Transform origin;
            private readonly AudioSource source;
            private readonly ParticleSystem burst;
            private readonly FeelPlayer feel;
            private readonly FeelPlayer quietFeel;
            private readonly float volume;

            internal WorldCue(Transform parent, string cue, float spatialBlend, float volume,
                int particles = 0, Color tint = default)
            {
                origin = new GameObject(cue + " feedback").transform;
                origin.SetParent(parent, false);
                this.volume = volume;
                source = AddSource(origin.gameObject, cue, spatialBlend, volume);
                if (particles > 0)
                    burst = AddContactBurst(origin, particles, tint);
                feel = FeelPlayer.ForEmitter(origin.gameObject, source, burst);
                if (cue == "Impact" && burst != null)
                {
                    var audioOnly = new GameObject("Impact audio player");
                    audioOnly.transform.SetParent(origin, false);
                    quietFeel = FeelPlayer.ForEmitter(audioOnly, source);
                }
            }

            internal void Play(Vector3 position, float intensity = 1f, bool particles = true)
            {
                Stop();
                origin.position = position;
                FeelPlayer player = particles ? feel : quietFeel;
                if (player != null)
                    player.Play(intensity);
                else
                {
                    source.volume = volume * intensity;
                    source.Play();
                    if (particles && burst != null)
                        burst.Play(false);
                }
            }

            internal void Stop()
            {
                feel?.Stop();
                quietFeel?.Stop();
                source.Stop();
                if (burst != null)
                    burst.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("SphereShot VR/Feedback/Probar audio y partículas")]
        private static void PreviewFeedback()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Entra en Play Mode antes de probar el feedback.");
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogWarning("No hay una cámara principal activa para mostrar la prueba.");
                return;
            }

            int activeListeners = 0;
            foreach (AudioListener listener in FindObjectsByType<AudioListener>())
                if (listener.isActiveAndEnabled)
                    activeListeners++;

            Install();
            instance.RenderShot(camera.transform.position + camera.transform.forward * 1.5f);
            instance.PlayClick();
            bool shotClipReady = instance.shotSource != null && instance.shotSource.clip != null;
            bool clickClipReady = instance.clickSource != null && instance.clickSource.clip != null;
            string shotOutput = HasBinding(instance.shotFeedback) || instance.shotFeel != null ? "MMF_Player" : $"clip cargado = {shotClipReady}";
            string clickOutput = HasBinding(instance.uiClickFeedback) || instance.clickFeel != null ? "MMF_Player" : $"clip cargado = {clickClipReady}";
            Debug.Log($"Feedback | Volumen: {AudioListener.volume:P0} | Audio en pausa: {AudioListener.pause} | " +
                $"AudioListeners activos: {activeListeners} | Clics: {instance.confirmedClicks} | Tiros: {instance.confirmedShots} | " +
                $"Salida del disparo: {shotOutput} | Salida del clic: {clickOutput}.", instance);
        }
#endif
    }
}
