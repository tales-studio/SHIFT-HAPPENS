using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftHappens.UI
{
    internal enum UITweenKind : byte
    {
        CanvasGroupAlpha,
        GraphicAlpha,
        AnchoredPosition,
        UniformScale,
        ShakeZ
    }

    internal sealed class UITweenRunner : MonoBehaviour
    {
        private const int InitialCapacity = 32;

        private struct Slot
        {
            public uint version;
            public bool active;
            public UITweenKind kind;
            public UIEase ease;
            public UITimeMode timeMode;
            public UnityEngine.Object target;
            public float elapsed;
            public float duration;
            public Vector2 start;
            public Vector2 end;
            public Action onComplete;
        }

        private static UITweenRunner instance;
        private static bool quitting;

        private Slot[] slots = new Slot[InitialCapacity];
        private readonly Stack<int> freeIndices = new Stack<int>(InitialCapacity);
        private readonly List<int> activeIndices = new List<int>(InitialCapacity);
        private int allocatedCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            quitting = false;
        }

        private static UITweenRunner EnsureInstance()
        {
            if (quitting || !Application.isPlaying) return null;
            if (instance != null) return instance;

            GameObject go = new GameObject("[UITweenRunner]");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            instance = go.AddComponent<UITweenRunner>();
            return instance;
        }

        private void OnApplicationQuit()
        {
            quitting = true;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        internal static TweenHandle StartTween(
            UITweenKind kind,
            UnityEngine.Object target,
            Vector2 start,
            Vector2 end,
            float duration,
            UIEase ease,
            UITimeMode timeMode,
            Action onComplete)
        {
            if (target == null) return TweenHandle.None;

            if (duration <= 0f || !Application.isPlaying)
            {
                ApplyValue(kind, target, start, end, 1f, ease);
                onComplete?.Invoke();
                return TweenHandle.None;
            }

            UITweenRunner runner = EnsureInstance();
            if (runner == null) return TweenHandle.None;

            return runner.Allocate(kind, target, start, end, duration, ease, timeMode, onComplete);
        }

        internal static bool IsAlive(int index, uint version)
        {
            if (instance == null || index < 0 || index >= instance.allocatedCount) return false;

            ref Slot slot = ref instance.slots[index];
            return slot.active && slot.version == version && slot.target != null;
        }

        internal static void Cancel(int index, uint version)
        {
            if (instance == null || index < 0 || index >= instance.allocatedCount) return;

            ref Slot slot = ref instance.slots[index];
            if (!slot.active || slot.version != version) return;

            slot.active = false;
            slot.version = NextVersion(slot.version);
            slot.target = null;
            slot.onComplete = null;
        }

        internal static void Complete(int index, uint version)
        {
            if (instance == null || index < 0 || index >= instance.allocatedCount) return;

            ref Slot slot = ref instance.slots[index];
            if (!slot.active || slot.version != version) return;

            UnityEngine.Object target = slot.target;
            UITweenKind kind = slot.kind;
            Vector2 start = slot.start;
            Vector2 end = slot.end;
            UIEase ease = slot.ease;
            Action callback = slot.onComplete;

            slot.active = false;
            slot.version = NextVersion(slot.version);
            slot.target = null;
            slot.onComplete = null;

            if (target != null) ApplyValue(kind, target, start, end, 1f, ease);
            callback?.Invoke();
        }

        private TweenHandle Allocate(
            UITweenKind kind,
            UnityEngine.Object target,
            Vector2 start,
            Vector2 end,
            float duration,
            UIEase ease,
            UITimeMode timeMode,
            Action onComplete)
        {
            int index;
            if (freeIndices.Count > 0)
            {
                index = freeIndices.Pop();
            }
            else
            {
                if (allocatedCount == slots.Length) Array.Resize(ref slots, slots.Length * 2);
                index = allocatedCount++;
            }

            ref Slot slot = ref slots[index];
            slot.version = NextVersion(slot.version);
            slot.active = true;
            slot.kind = kind;
            slot.ease = ease;
            slot.timeMode = timeMode;
            slot.target = target;
            slot.elapsed = 0f;
            slot.duration = duration;
            slot.start = start;
            slot.end = end;
            slot.onComplete = onComplete;

            activeIndices.Add(index);
            return new TweenHandle(index, slot.version);
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;
            float scaledDt = Time.deltaTime;

            for (int i = activeIndices.Count - 1; i >= 0; i--)
            {
                int slotIndex = activeIndices[i];
                ref Slot slot = ref slots[slotIndex];

                if (!slot.active || slot.target == null)
                {
                    ReclaimAt(i, slotIndex);
                    continue;
                }

                float dt = slot.timeMode == UITimeMode.Unscaled ? unscaledDt : scaledDt;
                slot.elapsed += dt;

                if (slot.elapsed < slot.duration)
                {
                    float progress = Mathf.Clamp01(slot.elapsed / slot.duration);
                    ApplyValue(slot.kind, slot.target, slot.start, slot.end, progress, slot.ease);
                    continue;
                }

                UnityEngine.Object target = slot.target;
                UITweenKind kind = slot.kind;
                Vector2 start = slot.start;
                Vector2 end = slot.end;
                UIEase ease = slot.ease;
                Action callback = slot.onComplete;

                ReclaimAt(i, slotIndex);

                if (target != null) ApplyValue(kind, target, start, end, 1f, ease);
                callback?.Invoke();
            }
        }

        private void ReclaimAt(int activeListIndex, int slotIndex)
        {
            ref Slot slot = ref slots[slotIndex];
            slot.active = false;
            slot.version = NextVersion(slot.version);
            slot.target = null;
            slot.onComplete = null;

            int last = activeIndices.Count - 1;
            activeIndices[activeListIndex] = activeIndices[last];
            activeIndices.RemoveAt(last);
            freeIndices.Push(slotIndex);
        }

        private static uint NextVersion(uint current)
        {
            uint next = current + 1;
            return next == 0 ? 1u : next;
        }

        private static void ApplyValue(UITweenKind kind, UnityEngine.Object target, Vector2 start, Vector2 end, float progress, UIEase ease)
        {
            switch (kind)
            {
                case UITweenKind.CanvasGroupAlpha:
                {
                    CanvasGroup group = (CanvasGroup)target;
                    group.alpha = Mathf.Clamp01(Mathf.LerpUnclamped(start.x, end.x, UIEasing.Evaluate(ease, progress)));
                    break;
                }
                case UITweenKind.GraphicAlpha:
                {
                    Graphic graphic = (Graphic)target;
                    Color color = graphic.color;
                    color.a = Mathf.Clamp01(Mathf.LerpUnclamped(start.x, end.x, UIEasing.Evaluate(ease, progress)));
                    graphic.color = color;
                    break;
                }
                case UITweenKind.AnchoredPosition:
                {
                    RectTransform rect = (RectTransform)target;
                    rect.anchoredPosition = Vector2.LerpUnclamped(start, end, UIEasing.Evaluate(ease, progress));
                    break;
                }
                case UITweenKind.UniformScale:
                {
                    Transform tr = (Transform)target;
                    float scale = Mathf.LerpUnclamped(start.x, end.x, UIEasing.Evaluate(ease, progress));
                    tr.localScale = new Vector3(scale, scale, scale);
                    break;
                }
                case UITweenKind.ShakeZ:
                {
                    Transform tr = (Transform)target;
                    float angle = UITween.ShakeAngle(progress, Mathf.RoundToInt(start.x), end.x);
                    tr.localRotation = Quaternion.Euler(0f, 0f, angle);
                    break;
                }
            }
        }
    }
}
