using System;
using TimelineUI.Model;
using TimelineUI.Playback;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TimelineUI.Sandbox
{
    // ---- User-defined data: plain fields on Clip / Marker subclasses ----

    /// <summary>Tints the bound object's color toward <see cref="Color"/> and back.</summary>
    public sealed class TintClip : Clip
    {
        public Color Color = new Color(1f, 0.3f, 0.2f);
    }

    /// <summary>Spawns a primitive above the bound object while the clip is active.</summary>
    public sealed class SpawnClip : Clip
    {
        public PrimitiveType Shape = PrimitiveType.Sphere;
        public float Size = 0.8f;
    }

    /// <summary>A marker that carries a message to log.</summary>
    public sealed class LogMarker : Marker
    {
        public string Message = "Hello from a marker";
    }

    // ---- User-defined behaviours: what the clips do during playback ----

    public sealed class TintBehaviour : ClipBehaviour<TintClip>
    {
        Renderer target;
        Color original;

        protected override void OnEnter(ClipContext context)
        {
            target = context.GetBinding<GameObject>()?.GetComponent<Renderer>();
            if (target != null) original = target.material.color;
        }

        // A function of time: the color depends only on where we are in the clip.
        protected override void Evaluate(ClipContext context)
        {
            if (target == null) return;
            var amount = (float)Math.Sin(context.NormalizedTime * Math.PI);
            target.material.color = Color.Lerp(original, Clip.Color, amount);
        }

        protected override void OnExit(ClipContext context)
        {
            if (target != null) target.material.color = original;
            target = null;
        }
    }

    public sealed class SpawnBehaviour : ClipBehaviour<SpawnClip>
    {
        GameObject instance;

        // Creating objects cannot be undone by seeking, so it happens on enter and exit.
        protected override void OnEnter(ClipContext context)
        {
            instance = GameObject.CreatePrimitive(Clip.Shape);
            instance.name = $"Spawned ({Clip.Name})";
        }

        protected override void Evaluate(ClipContext context)
        {
            if (instance == null) return;
            var anchor = context.GetBinding<GameObject>();
            var basePosition = anchor != null ? anchor.transform.position : Vector3.zero;
            var t = (float)context.NormalizedTime;
            instance.transform.position = basePosition + Vector3.up * (1.2f + t);
            instance.transform.localScale = Vector3.one * (Clip.Size * Mathf.Sin(t * Mathf.PI));
        }

        protected override void OnExit(ClipContext context) => Release();

        protected override void OnDestroy() => Release();

        void Release()
        {
            if (instance != null) Object.Destroy(instance);
            instance = null;
        }
    }

    /// <summary>Applies property tracks to the bound object's position.</summary>
    public sealed class PositionApplier : IPropertyApplier
    {
        public void Apply(PropertyContext context)
        {
            if (!(context.Binding is GameObject target)) return;
            var transform = target.transform;
            var position = transform.localPosition;
            // Record each axis on its own, so that muting the X track puts back X only.
            // The lambdas capture nothing, so recording on every call allocates nothing.
            switch (context.Track.PropertyPath)
            {
                case "position.x":
                    context.State.Record(transform, "localPosition.x", t => t.localPosition.x, (t, v) => t.localPosition = new Vector3(v, t.localPosition.y, t.localPosition.z));
                    position.x = context.Value;
                    break;
                case "position.y":
                    context.State.Record(transform, "localPosition.y", t => t.localPosition.y, (t, v) => t.localPosition = new Vector3(t.localPosition.x, v, t.localPosition.z));
                    position.y = context.Value;
                    break;
                default:
                    return;
            }
            transform.localPosition = position;
        }
    }
}
