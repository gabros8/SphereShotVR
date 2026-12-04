using System;
using System.Reflection;
using UnityEngine;

namespace SphereShotVR
{
    internal sealed class FeelPlayer
    {
        private const string Namespace = "MoreMountains.Feedbacks.";
        private static readonly Type PlayerType = Type.GetType(Namespace + "MMF_Player, MoreMountains.Tools");
        private static readonly Assembly RuntimeAssembly = PlayerType?.Assembly;
        private static readonly Type FeedbackType = RuntimeAssembly?.GetType(Namespace + "MMF_Feedback");
        private static readonly Type TweenType = RuntimeAssembly?.GetType("MoreMountains.Tools.MMTweenType");
        private readonly Component player;
        private readonly Action<Vector3, float, bool> play;
        private readonly Action stop;

        private FeelPlayer(Component component)
        {
            player = component;
            Set(player, "AutoInitialization", false);
            SetEnum(player, "InitializationMode", "Script");
            SetEnum(player, "PlayerTimescaleMode", "Unscaled");
            Set(player, "ForceTimescaleMode", true);
            play = (Action<Vector3, float, bool>)PlayerType
                .GetMethod("PlayFeedbacks", new[] { typeof(Vector3), typeof(float), typeof(bool) })
                .CreateDelegate(typeof(Action<Vector3, float, bool>), player);
            stop = (Action)PlayerType.GetMethod("StopFeedbacks", Type.EmptyTypes)
                .CreateDelegate(typeof(Action), player);
        }

        internal static FeelPlayer ForEmitter(GameObject owner, AudioSource source, ParticleSystem particles = null)
        {
            return Create(owner, sequence =>
            {
                if (source != null)
                {
                    var audio = NewFeedback("MMF_AudioSource");
                    Set(audio, "TargetAudioSource", source);
                    Set(audio, "RandomSfx", Array.Empty<AudioClip>());
                    Set(audio, "MinVolume", source.volume);
                    Set(audio, "MaxVolume", source.volume);
                    Set(audio, "MinPitch", source.spatialBlend > 0f ? 0.96f : 1f);
                    Set(audio, "MaxPitch", source.spatialBlend > 0f ? 1.04f : 1f);
                    sequence.Add(audio);
                }
                if (particles != null)
                {
                    var burst = NewFeedback("MMF_Particles");
                    Set(burst, "BoundParticleSystem", particles);
                    Set(burst, "RandomParticleSystems", new System.Collections.Generic.List<ParticleSystem>());
                    Set(burst, "DeclaredDuration", particles.main.duration);
                    sequence.Add(burst);
                }
            });
        }

        internal static FeelPlayer ForScale(Transform target, float duration, float peak, bool verticalOnly = false)
        {
            return Create(target.gameObject, sequence =>
            {
                object scale = NewFeedback("MMF_Scale");
                Set(scale, "AnimateScaleTarget", target);
                Set(scale, "AnimateScaleDuration", duration);
                Set(scale, "AllowAdditivePlays", true);
                Set(scale, "AnimateX", !verticalOnly);
                Set(scale, "AnimateZ", !verticalOnly);
                Set(scale, "RemapCurveZero", 1f);
                Set(scale, "RemapCurveOne", peak);

                var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.28f, 1f), new Keyframe(1f, 0f));
                object tween = Activator.CreateInstance(TweenType, curve, "", "", Array.Empty<int>());
                Set(scale, "AnimateScaleTweenX", tween);
                Set(scale, "AnimateScaleTweenY", tween);
                Set(scale, "AnimateScaleTweenZ", tween);
                sequence.Add(scale);
            });
        }

        internal void Play(float intensity = 1f) => play(player.transform.position, intensity, false);
        internal void Stop() => stop();

        private static FeelPlayer Create(GameObject owner, Action<FeelPlayer> configure)
        {
            if (PlayerType == null)
                return null;

            Component component = null;
            try
            {
                component = owner.AddComponent(PlayerType);
                var sequence = new FeelPlayer(component);
                configure(sequence);
                PlayerType.GetMethod("PreInitialization").Invoke(sequence.player, null);
                PlayerType.GetMethod("Initialization", new[] { typeof(bool) })
                    .Invoke(sequence.player, new object[] { true });
                return sequence;
            }
            catch (Exception error)
            {
                if (component != null)
                    UnityEngine.Object.Destroy(component);
                Debug.LogWarning($"No se pudo iniciar FEEL para {owner.name}. {error.GetBaseException().Message}", owner);
                return null;
            }
        }

        private static object NewFeedback(string name) =>
            Activator.CreateInstance(RuntimeAssembly.GetType(Namespace + name));

        private void Add(object feedback) =>
            PlayerType.GetMethod("AddFeedback", new[] { FeedbackType, typeof(bool) })
                .Invoke(player, new[] { feedback, (object)false });

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field).SetValue(target, value);

        private static void SetEnum(object target, string field, string value)
        {
            FieldInfo member = target.GetType().GetField(field);
            member.SetValue(target, Enum.Parse(member.FieldType, value));
        }
    }
}
