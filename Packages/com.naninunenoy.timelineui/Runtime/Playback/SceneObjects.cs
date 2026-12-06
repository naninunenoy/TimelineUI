using UnityEngine;

namespace TimelineUI.Playback
{
    /// <summary>
    /// Creating and destroying objects from a <see cref="ClipBehaviour"/> so that it works both in Play Mode
    /// and in an editor preview outside Play Mode.
    /// </summary>
    /// <remarks>
    /// Outside Play Mode, <see cref="Object.Destroy(Object)"/> does not work and created objects would be saved with
    /// the scene. Also avoid <c>Renderer.material</c> there: it copies the material into the scene.
    /// Use a <see cref="MaterialPropertyBlock"/> instead.
    /// </remarks>
    public static class SceneObjects
    {
        /// <summary>True outside Play Mode, for example in the editor preview.</summary>
        public static bool IsEditMode => !Application.isPlaying;

        /// <summary>
        /// Marks an object a behaviour created, so that outside Play Mode it is not saved with the scene.
        /// For a GameObject, its children are marked too. Destroy it with <see cref="Destroy"/> in OnExit or OnDestroy.
        /// </summary>
        public static T MarkTemporary<T>(T obj) where T : Object
        {
            if (obj == null || !IsEditMode) return obj;
            if (obj is GameObject gameObject)
            {
                foreach (var transform in gameObject.GetComponentsInChildren<Transform>(true))
                {
                    transform.gameObject.hideFlags |= HideFlags.DontSave;
                }
            }
            else
            {
                obj.hideFlags |= HideFlags.DontSave;
            }
            return obj;
        }

        /// <summary><see cref="Object.Destroy(Object)"/> in Play Mode, <see cref="Object.DestroyImmediate(Object)"/> outside it.</summary>
        public static void Destroy(Object obj)
        {
            if (obj == null) return;
            if (IsEditMode) Object.DestroyImmediate(obj);
            else Object.Destroy(obj);
        }
    }
}
