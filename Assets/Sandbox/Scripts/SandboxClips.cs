using System;
using TimelineUI.Model;
using TimelineUI.Playback;
using UnityEngine;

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
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP
        static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

        // A property block, not renderer.material: that would copy the material (into the scene, outside Play Mode).
        MaterialPropertyBlock block;
        Renderer target;
        int colorId;
        Color original;

        protected override void OnCreate() => block = new MaterialPropertyBlock();

        protected override void OnEnter(ClipContext context)
        {
            var bound = context.GetBinding<GameObject>();
            target = bound != null ? bound.GetComponent<Renderer>() : null;
            if (target == null) return;
            var material = target.sharedMaterial;
            colorId = material != null && material.HasProperty(BaseColorId) ? BaseColorId : ColorId;
            original = material != null && material.HasProperty(colorId) ? material.GetColor(colorId) : Color.white;

            // Remember the renderer's property block, so that a preview can put it back.
            context.State.Record(target, "propertyBlock", r =>
            {
                var saved = new MaterialPropertyBlock();
                r.GetPropertyBlock(saved);
                return saved;
            }, (r, saved) => r.SetPropertyBlock(saved.isEmpty ? null : saved));
        }

        // A function of time: the color depends only on where we are in the clip.
        protected override void Evaluate(ClipContext context)
        {
            if (target == null) return;
            var amount = (float)Math.Sin(context.NormalizedTime * Math.PI);
            SetColor(Color.Lerp(original, Clip.Color, amount));
        }

        protected override void OnExit(ClipContext context)
        {
            if (target != null) SetColor(original);
            target = null;
        }

        void SetColor(Color color)
        {
            target.GetPropertyBlock(block);
            block.SetColor(colorId, color);
            target.SetPropertyBlock(block);
        }
    }

    public sealed class SpawnBehaviour : ClipBehaviour<SpawnClip>
    {
        GameObject instance;

        // Creating objects cannot be undone by seeking, so it happens on enter and exit.
        protected override void OnEnter(ClipContext context)
        {
            // Not saved with the scene when created in the editor preview.
            instance = SceneObjects.MarkTemporary(GameObject.CreatePrimitive(Clip.Shape));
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
            SceneObjects.Destroy(instance); // DestroyImmediate outside Play Mode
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
