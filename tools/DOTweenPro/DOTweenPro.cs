// Replacement for DOTweenPro.dll in the PC build (Monolith-WinHost).
//
// The installer copied an Il2CppDumper "DummyDll" stub for this assembly. A stub keeps every type, field and method signature,
// so prefabs deserialise and the xLua wrap code binds, but every method body is a bare `ret`: no DOTween Pro component ever
// created a tween, and everything the game animates through them (damage numbers, popups, fades) stayed frozen on PC.
// This file keeps the stub's public surface exactly (checked by check_surface.cs) and gives it real behaviour, written against
// the DOTween.dll and DOTween.Modules.dll that ship next to it. DOTweenAnimation lives in DOTweenPro.Scripts.dll
// (DOTweenProScripts.cs) because the original is split across the two assemblies.
// The original Pro source is not available, so the behaviour is written from the documented DOTween Pro behaviour; the
// places where that leaves a guess are called out in the comments.
using System;
using System.Collections.Generic;
using DG.Tweening.Core;
using DG.Tweening.Core.Easing;
using DG.Tweening.Core.Enums;
using DG.Tweening.Plugins.Core;
using DG.Tweening.Plugins.Core.PathCore;
using DG.Tweening.Plugins.Options;
using UnityEngine;
using UnityEngine.Events;

namespace DG.Tweening.Core
{
    // What a DOTweenVisualManager does when its object is disabled.
    // The integer values are serialized in the game's prefabs and scenes, so they must match the stub exactly.
    public enum OnDisableBehaviour
    {
        None = 0,
        Pause = 1,
        Rewind = 2,
        Kill = 3,
        KillAndComplete = 4,
        DestroyGameObject = 5
    }

    // What a DOTweenVisualManager does when its object is enabled.
    // The integer values are serialized in the game's prefabs and scenes, so they must match the stub exactly.
    public enum OnEnableBehaviour
    {
        None = 0,
        Play = 1,
        Restart = 2,
        RestartFromSpawnPoint = 3
    }

    // Preset picked in the visual manager inspector. Editor only, but the value is serialized, so the enum must exist.
    public enum VisualManagerPreset
    {
        Custom = 0,
        PoolingSystem = 1
    }

    // Base class of DOTweenAnimation and DOTweenPath: the tween settings they share and the playback API the game calls.
    // It is abstract because each subclass builds its own tween; the shared settings are applied by ApplyCommonSettings.
    [AddComponentMenu("")]
    public abstract class ABSAnimationComponent : MonoBehaviour
    {
        // How the tween is updated (Normal, Late or Fixed). Serialized; the default 0 is Normal.
        public UpdateType updateType;
        // True when the duration is read as a speed (units per second). Serialized; off by default like DOTween's own default.
        public bool isSpeedBased;
        // Whether the onStart UnityEvent is wired to the tween. Serialized; off until the inspector enables it.
        public bool hasOnStart;
        // Whether the onPlay UnityEvent is wired to the tween. Serialized; off until the inspector enables it.
        public bool hasOnPlay;
        // Whether the onUpdate UnityEvent is wired to the tween. Serialized; off until the inspector enables it.
        public bool hasOnUpdate;
        // Whether the onStepComplete UnityEvent is wired to the tween. Serialized; off until the inspector enables it.
        public bool hasOnStepComplete;
        // Whether the onComplete UnityEvent is wired to the tween. Serialized; off until the inspector enables it.
        public bool hasOnComplete;
        // Whether the onTweenCreated UnityEvent is invoked once the tween exists. Serialized; off until the inspector enables it.
        public bool hasOnTweenCreated;
        // Whether the onRewind UnityEvent is wired to the tween. Serialized; off until the inspector enables it.
        public bool hasOnRewind;
        // Called when the tween starts. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onStart;
        // Called each time the tween plays. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onPlay;
        // Called on every tween update. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onUpdate;
        // Called at the end of every loop. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onStepComplete;
        // Called when the tween completes. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onComplete;
        // Called right after the tween has been created. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onTweenCreated;
        // Called when the tween is rewound. Serialized; Unity creates the empty event when the prefab is loaded.
        public UnityEvent onRewind;
        // The tween this component built, or null before it exists and after it was killed. Not serialized (Tween is not).
        public Tween tween;

        // Plays every tween of this object.
        public abstract void DOPlay();

        // Plays every tween of this object backwards.
        public abstract void DOPlayBackwards();

        // Plays every tween of this object forwards.
        public abstract void DOPlayForward();

        // Pauses every tween of this object.
        public abstract void DOPause();

        // Pauses the tweens of this object that play and resumes the ones that are paused.
        public abstract void DOTogglePause();

        // Rewinds the tweens of this object to their start.
        public abstract void DORewind();

        // Restarts the tweens of this object from the beginning.
        public abstract void DORestart();

        // Restarts the tweens of this object; fromHere re-reads a relative tween's start from the object's current position.
        public abstract void DORestart(bool fromHere);

        // Jumps the tweens of this object to their end.
        public abstract void DOComplete();

        // Kills the tweens of this object.
        public abstract void DOKill();

        // Applies the settings every DOTween Pro component shares to a new tween, then plays or pauses it.
        // tw is the new tween; setTarget is the object DOTween groups it under (what DOPlay and DOKill address).
        // delay, loops, loopType, autoKill, easeType, easeCurve, id and isIndependentUpdate are the concrete component's values.
        // autoPlay is the component's setting; andPlay is false when the caller wants the tween created paused.
        // It lives here so DOTweenAnimation and DOTweenPath cannot drift apart in anything but how the tween is built.
        protected void ApplyCommonSettings(Tween tw, GameObject setTarget, float delay, int loops, LoopType loopType,
            bool autoKill, Ease easeType, AnimationCurve easeCurve, string id, bool isIndependentUpdate, bool autoPlay,
            bool andPlay)
        {
            tw.SetTarget(setTarget).SetDelay(delay).SetLoops(loops, loopType).SetAutoKill(autoKill);
            // Clear the reference only if it still points at this tween: a recreated tween may already be assigned to it.
            tw.OnKill(delegate { if (tween == tw) tween = null; });
            if (isSpeedBased) tw.SetSpeedBased();
            if (easeType == Ease.INTERNAL_Custom) tw.SetEase(easeCurve); else tw.SetEase(easeType);
            if (!string.IsNullOrEmpty(id)) tw.SetId(id);
            tw.SetUpdate(updateType, isIndependentUpdate);

            if (hasOnStart && onStart != null) tw.OnStart(onStart.Invoke);
            if (hasOnPlay && onPlay != null) tw.OnPlay(onPlay.Invoke);
            if (hasOnUpdate && onUpdate != null) tw.OnUpdate(onUpdate.Invoke);
            if (hasOnStepComplete && onStepComplete != null) tw.OnStepComplete(onStepComplete.Invoke);
            if (hasOnComplete && onComplete != null) tw.OnComplete(onComplete.Invoke);
            if (hasOnRewind && onRewind != null) tw.OnRewind(onRewind.Invoke);

            if (andPlay && autoPlay) tw.Play(); else tw.Pause();
            if (hasOnTweenCreated && onTweenCreated != null) onTweenCreated.Invoke();
        }
    }
}

namespace DG.Tweening
{
    // Reports which Pro add-on is installed; DOTween reads the Version field by reflection.
    // The stub does not carry the real version number, so it names this replacement instead of inventing one.
    class DOTweenPro
    {
        // The Pro version string. "Monolith-replacement" because the original's number is not recorded anywhere in the dump.
        public static readonly string Version = "Monolith-replacement";
    }

    // Which gizmos the DOTweenPath inspector shows. Editor only, but serialized on the component, so the enum must exist.
    public enum DOTweenInspectorMode
    {
        Default = 0,
        InfoAndWaypointsOnly = 1,
        Developer = 2,
        OnlyPath = 3
    }

    // How the DOTweenPath handles are drawn in the scene view. Editor only, but serialized.
    public enum HandlesDrawMode
    {
        Orthographic = 0,
        Perspective = 1
    }

    // Which handles the DOTweenPath inspector offers when editing a waypoint. Editor only, but serialized.
    public enum HandlesType
    {
        Free = 0,
        Full = 1
    }

    // Shape of the DOSpiral radius: it grows for the whole tween, or grows and then shrinks back.
    public enum SpiralMode
    {
        Expand = 0,
        ExpandThenContract = 1
    }

    // Restarts, pauses or kills the sibling DOTween Pro component when its object is enabled or disabled.
    // The game uses it for pooled objects, which are reused with SetActive instead of being instantiated again.
    [AddComponentMenu("")]
    public class DOTweenVisualManager : MonoBehaviour
    {
        // The preset chosen in the inspector. Serialized; it has no runtime effect, the two behaviours below carry the settings.
        public VisualManagerPreset preset;
        // What to do when the object is enabled. Serialized; the default 0 is None.
        public OnEnableBehaviour onEnableBehaviour;
        // What to do when the object is disabled. Serialized; the default 0 is None.
        public OnDisableBehaviour onDisableBehaviour;
        // Set when RestartFromSpawnPoint is pending; the restart runs in Update, after the pool has placed the object.
        private bool _requiresRestartFromSpawnPoint;
        // The DOTween Pro component on the same object that this manager drives, found in Awake.
        private ABSAnimationComponent _animComponent;

        // Finds the animation component this manager drives.
        private void Awake()
        {
            _animComponent = GetComponent<ABSAnimationComponent>();
        }

        // Runs a pending RestartFromSpawnPoint one frame after the object was enabled, so a pool has moved it to its spawn point first.
        private void Update()
        {
            if (!_requiresRestartFromSpawnPoint) return;
            _requiresRestartFromSpawnPoint = false;
            if (_animComponent != null) _animComponent.DORestart(true);
        }

        // Applies onEnableBehaviour to the animation component.
        private void OnEnable()
        {
            if (_animComponent == null) return;
            switch (onEnableBehaviour)
            {
                case OnEnableBehaviour.Play:
                    _animComponent.DOPlay();
                    break;
                case OnEnableBehaviour.Restart:
                    _animComponent.DORestart();
                    break;
                case OnEnableBehaviour.RestartFromSpawnPoint:
                    _requiresRestartFromSpawnPoint = true;
                    break;
            }
        }

        // Applies onDisableBehaviour to the animation component.
        private void OnDisable()
        {
            if (_animComponent == null) return;
            _requiresRestartFromSpawnPoint = false;
            switch (onDisableBehaviour)
            {
                case OnDisableBehaviour.Pause:
                    _animComponent.DOPause();
                    break;
                case OnDisableBehaviour.Rewind:
                    _animComponent.DORewind();
                    break;
                case OnDisableBehaviour.Kill:
                    _animComponent.DOKill();
                    break;
                case OnDisableBehaviour.KillAndComplete:
                    _animComponent.DOComplete();
                    _animComponent.DOKill();
                    break;
                case OnDisableBehaviour.DestroyGameObject:
                    _animComponent.DOKill();
                    Destroy(gameObject);
                    break;
            }
        }
    }

    // Moves the object along a waypoint path (the DOTween Pro "DOTween Path" component).
    // The serialized waypoints are `wps`; like the original, the tween is created in Awake.
    // Defaults below are the inspector defaults as recalled from DOTween Pro, not verified against its source; a prefab's own
    // serialized value always overrides them, so they only matter for a component added from code.
    [AddComponentMenu("DOTween/DOTween Path")]
    public class DOTweenPath : ABSAnimationComponent
    {
        // Raised by Reset, which Unity calls in the editor when the component is added. Never raised at runtime.
        public static event Action<DOTweenPath> OnReset;

        // Seconds to wait before the tween starts. Serialized; 0 means start at once.
        public float delay;
        // Seconds the path takes. Serialized; 1 is the recalled inspector default.
        public float duration = 1f;
        // Easing of the movement along the path. Serialized; Linear is the recalled default for a path.
        public Ease easeType = Ease.Linear;
        // The curve used when easeType is Ease.INTERNAL_Custom. Serialized; the default is a straight 0 to 1 line (no easing).
        public AnimationCurve easeCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
        // How many times the path plays; -1 means forever. Serialized; 1 plays it once.
        public int loops = 1;
        // Optional id that DOPlayById and friends use to address this tween. Serialized; empty means no id.
        public string id = "";
        // What a repeat does when loops is more than 1. Serialized; Restart is DOTween's own default.
        public LoopType loopType = LoopType.Restart;
        // How the object is rotated while it travels. Serialized; None leaves its rotation alone.
        public OrientType orientType = OrientType.None;
        // The transform to look at when orientType is LookAtTransform. Serialized; null when unused.
        public Transform lookAtTransform;
        // The point to look at when orientType is LookAtPosition. Serialized; unused otherwise.
        public Vector3 lookAtPosition;
        // How far ahead on the path (0..1) the object looks when orientType is ToPath. Serialized; a small look-ahead keeps it smooth.
        public float lookAhead = 0.01f;
        // Whether the tween plays as soon as it is created. Serialized; on, as the component's name suggests.
        public bool autoPlay = true;
        // Whether the tween is destroyed when it completes. Serialized; on is DOTween's own default.
        public bool autoKill = true;
        // Whether the waypoints are offsets from where the object starts. Serialized; off means world or local positions.
        public bool relative;
        // Whether the waypoints are in local space. Serialized; off means world space.
        public bool isLocal;
        // Whether the path joins its last waypoint back to its first. Serialized; off is an open path.
        public bool isClosedPath;
        // Subdivisions per path segment, for curved paths. Serialized; 10 is the recalled default.
        public int pathResolution = 10;
        // Whether the path is 3D or flattened for a 2D game. Serialized; Full3D is the general case.
        public PathMode pathMode = PathMode.Full3D;
        // Rotation axes that stay locked while orienting along the path. Serialized; None locks nothing.
        public AxisConstraint lockRotation = AxisConstraint.None;
        // Whether forwardDirection and upDirection replace the default look-at axes. Serialized; off uses the defaults.
        public bool assignForwardAndUp;
        // The axis that points along the path when assignForwardAndUp is on. Serialized; forward is Unity's own convention.
        public Vector3 forwardDirection = Vector3.forward;
        // The axis that points up when assignForwardAndUp is on. Serialized; up is Unity's own convention.
        public Vector3 upDirection = Vector3.up;
        // Whether a Rigidbody on this object is moved instead of its transform. Serialized; off moves the transform.
        public bool tweenRigidbody;
        // The waypoints the author placed. Serialized; the tween starts at the object's own position, then visits these.
        public List<Vector3> wps = new List<Vector3>();
        // The waypoints plus the start position as the editor stores them. Serialized for the editor; the runtime tween reads wps.
        public List<Vector3> fullWps = new List<Vector3>();
        // The DOTween path object the editor builds for its gizmos. Kept for field parity; the runtime builds its own in Awake.
        public Path path;
        // Which info the inspector shows. Editor only, but serialized.
        public DOTweenInspectorMode inspectorMode;
        // Straight segments, a smooth curve, or Bezier handles. Serialized; Linear needs no extra control points.
        public PathType pathType = PathType.Linear;
        // Which handles the scene view offers. Editor only, but serialized.
        public HandlesType handlesType;
        // Whether the editor previews the path while editing. Editor only, but serialized.
        public bool livePreview = true;
        // Orthographic or perspective handle drawing. Editor only, but serialized.
        public HandlesDrawMode handlesDrawMode;
        // Size of the perspective handles. Editor only, but serialized; 0.5 is the recalled default.
        public float perspectiveHandleSize = 0.5f;
        // Whether the editor labels the waypoints with their index. Editor only, but serialized.
        public bool showIndexes = true;
        // Whether the editor labels each segment with its length. Editor only, but serialized.
        public bool showWpLength;
        // Gizmo colour of the path in the editor; also passed to DOTween as the path's gizmo colour. Recalled default: half-transparent white.
        public Color pathColor = new Color(1f, 1f, 1f, 0.5f);
        // The object's position when the editor last rebuilt the path. Editor only, but serialized.
        public Vector3 lastSrcPosition;
        // The object's rotation when the editor last rebuilt the path. Editor only, but serialized.
        public Quaternion lastSrcRotation;
        // Whether the waypoint list is expanded in the inspector. Editor only, but serialized.
        public bool wpsDropdown;
        // Height the editor's "drop to floor" button leaves above the ground. Editor only, but serialized.
        public float dropToFloorOffset;
        // The original cached a reflection handle for DOPath here. Kept for field parity with the stub; this build never reads it.
#pragma warning disable 0169
        private static System.Reflection.MethodInfo _miCreateTween;
#pragma warning restore 0169

        // Raises OnReset for the editor.
        private static void Dispatch_OnReset(DOTweenPath p)
        {
            if (OnReset != null) OnReset(p);
        }

        // Builds the path tween from wps and applies the shared settings. Does nothing when there are no waypoints.
        private void Awake()
        {
            if (wps == null || wps.Count < 1) return;
            Vector3[] points = wps.ToArray();
            // pathColor is the editor gizmo colour; DOTween takes it as an optional parameter.
            Color? gizmo = pathColor;
            Rigidbody rb = tweenRigidbody ? GetComponent<Rigidbody>() : null;
            TweenerCore<Vector3, Path, PathOptions> pathTween;
            if (rb != null)
                pathTween = isLocal ? rb.DOLocalPath(points, duration, pathType, pathMode, pathResolution, gizmo)
                                    : rb.DOPath(points, duration, pathType, pathMode, pathResolution, gizmo);
            else
                pathTween = isLocal ? transform.DOLocalPath(points, duration, pathType, pathMode, pathResolution, gizmo)
                                    : transform.DOPath(points, duration, pathType, pathMode, pathResolution, gizmo);
            if (pathTween == null) return;

            pathTween.SetOptions(isClosedPath, AxisConstraint.None, lockRotation);
            ApplyOrientation(pathTween);
            if (relative) pathTween.SetRelative();

            tween = pathTween;
            ApplyCommonSettings(pathTween, gameObject, delay, loops, loopType, autoKill, easeType, easeCurve, id,
                false, autoPlay, true);
        }

        // Makes the tweened object face along the path, at a transform or at a point, as orientType says.
        // pathTween is the tween to configure. The forward and up axes are only passed when assignForwardAndUp is on.
        private void ApplyOrientation(TweenerCore<Vector3, Path, PathOptions> pathTween)
        {
            Vector3? fwd = assignForwardAndUp ? (Vector3?)forwardDirection : null;
            Vector3? up = assignForwardAndUp ? (Vector3?)upDirection : null;
            switch (orientType)
            {
                case OrientType.ToPath:
                    pathTween.SetLookAt(lookAhead, fwd, up);
                    break;
                case OrientType.LookAtTransform:
                    if (lookAtTransform != null) pathTween.SetLookAt(lookAtTransform, fwd, up);
                    break;
                case OrientType.LookAtPosition:
                    pathTween.SetLookAt(lookAtPosition, fwd, up);
                    break;
            }
        }

        // Tells editor listeners that the component was reset.
        private void Reset()
        {
            Dispatch_OnReset(this);
        }

        // Kills the tween so DOTween does not keep updating a destroyed object.
        private void OnDestroy()
        {
            if (tween != null && tween.IsActive()) tween.Kill();
            tween = null;
        }

        // Plays the tweens grouped under this object.
        public override void DOPlay() { DOTween.Play(gameObject); }

        // Plays the tweens grouped under this object that carry the given id.
        public void DOPlayById(string id) { DOTween.Play(gameObject, id); }

        // Plays every tween in the scene that carries the given id.
        public void DOPlayAllById(string id) { DOTween.Play(id); }

        // Plays the tweens grouped under this object backwards.
        public override void DOPlayBackwards() { DOTween.PlayBackwards(gameObject); }

        // Plays the tweens grouped under this object forwards.
        public override void DOPlayForward() { DOTween.PlayForward(gameObject); }

        // Pauses the tweens grouped under this object.
        public override void DOPause() { DOTween.Pause(gameObject); }

        // Toggles pause on the tweens grouped under this object.
        public override void DOTogglePause() { DOTween.TogglePause(gameObject); }

        // Rewinds the tweens grouped under this object.
        public override void DORewind() { DOTween.Rewind(gameObject); }

        // Restarts the tweens grouped under this object.
        public override void DORestart() { DORestart(false); }

        // Restarts the tweens grouped under this object. fromHere is accepted for the shared API; a path tween has nothing to re-read.
        public override void DORestart(bool fromHere)
        {
            if (tween == null) return;
            DOTween.Restart(gameObject);
        }

        // Completes the tweens grouped under this object.
        public override void DOComplete() { DOTween.Complete(gameObject); }

        // Kills the tweens grouped under this object and forgets this component's tween.
        public override void DOKill()
        {
            DOTween.Kill(gameObject);
            tween = null;
        }

        // Kills every tween in the scene that carries the given id.
        public void DOKillAllById(string id) { DOTween.Kill(id); }

        // Returns this component's tween, or null when it has none.
        public Tween GetTween() { return tween; }

        // Returns the points the editor draws the path through. Only the editor calls it, so the stored waypoints are enough.
        public Vector3[] GetDrawPoints()
        {
            return wps != null ? wps.ToArray() : new Vector3[0];
        }

        // Returns the waypoints preceded by the object's own position, which is where a path tween starts.
        public Vector3[] GetFullWps()
        {
            int count = wps != null ? wps.Count : 0;
            Vector3[] result = new Vector3[count + 1];
            result[0] = isLocal ? transform.localPosition : transform.position;
            for (int i = 0; i < count; i++) result[i + 1] = wps[i];
            return result;
        }

        // Part of the shared API for relative tweens. A path tween keeps its waypoints relative on its own (SetRelative), so nothing to do.
        public void ReEvaluateRelativeTween()
        {
        }
    }
}

namespace DG.Tweening.Plugins
{
    // Per-tween options of the spiral plugin. DOSpiral fills in everything except unit and axisQ.
    public struct SpiralOptions : IPlugOptions
    {
        // How far the spiral travels along its axis over the whole tween. Set by DOSpiral.
        public float depth;
        // How many turns the spiral makes per second. Set by DOSpiral.
        public float frequency;
        // Scale of the spiral radius. Set by DOSpiral.
        public float speed;
        // Whether the radius only grows, or grows then shrinks. Set by DOSpiral.
        public SpiralMode mode;
        // Whether positions are rounded to whole numbers. Set by DOSpiral.
        public bool snapping;
        // Present in the original options struct. Kept for layout parity with the stub; this plugin never reads it.
        internal float unit;
        // Rotation that turns the spiral's own Z axis onto the requested axis. Set by SpiralPlugin.SetChangeValue.
        internal Quaternion axisQ;

        // Clears the options so a recycled tween starts clean (DOTween calls this when it reuses a tween).
        public void Reset()
        {
            depth = frequency = speed = 0f;
            mode = SpiralMode.Expand;
            snapping = false;
            unit = 0f;
            axisQ = Quaternion.identity;
        }
    }

    // Moves a Vector3 around a start point in a spiral (DOSpiral); the tween's end value is the spiral axis.
    // The original curve is not available, so this follows the documented behaviour only: the radius grows with the eased
    // progress (or grows then shrinks), the angle advances `frequency` turns per second and `depth` pushes along the axis.
    public class SpiralPlugin : ABSTweenPlugin<Vector3, Vector3, SpiralOptions>
    {
        // Radians in one full turn of the spiral; the angle is turns times this.
        private const float RadiansPerTurn = Mathf.PI * 2f;

        // The one shared plugin instance; plugins hold no per-tween state, so DOTween can reuse it for every spiral.
        private static SpiralPlugin _instance;

        // The axis DOSpiral uses when none is given. Forward, so the spiral lies in the XY plane, which is the 2D case.
        public static readonly Vector3 DefaultDirection = Vector3.forward;

        // Returns the shared plugin instance, creating it on first use.
        public static ABSTweenPlugin<Vector3, Vector3, SpiralOptions> Get()
        {
            if (_instance == null) _instance = new SpiralPlugin();
            return _instance;
        }

        // Nothing to clear: all per-tween state is in SpiralOptions.
        public override void Reset(TweenerCore<Vector3, Vector3, SpiralOptions> t) { }

        // A spiral cannot run "from": the end value is the axis, not a position, so there is nothing to swap.
        public override void SetFrom(TweenerCore<Vector3, Vector3, SpiralOptions> t, bool isRelative) { }

        // Same as above, for a given from value.
        public override void SetFrom(TweenerCore<Vector3, Vector3, SpiralOptions> t, Vector3 fromValue,
            bool setImmediately, bool isRelative) { }

        // The start value is the position the tweened object has when the tween starts.
        public override Vector3 ConvertToStartValue(TweenerCore<Vector3, Vector3, SpiralOptions> t, Vector3 value)
        {
            return value;
        }

        // The end value is an axis, which has no relative form.
        public override void SetRelativeEndValue(TweenerCore<Vector3, Vector3, SpiralOptions> t) { }

        // Stores the normalised axis and the rotation that turns the spiral's Z axis onto it.
        public override void SetChangeValue(TweenerCore<Vector3, Vector3, SpiralOptions> t)
        {
            Vector3 axis = t.endValue.sqrMagnitude > 0f ? t.endValue.normalized : DefaultDirection;
            t.changeValue = axis;
            t.plugOptions.axisQ = Quaternion.LookRotation(axis);
        }

        // A speed-based spiral has no length to divide by, so one unit of progress takes 1/unitsXSecond seconds.
        public override float GetSpeedBasedDuration(SpiralOptions options, float unitsXSecond, Vector3 changeValue)
        {
            return 1f / unitsXSecond;
        }

        // Places the tweened object on the spiral for the given elapsed time and writes it with the setter.
        // The arguments are DOTween's fixed plugin signature; only options, t, setter, elapsed, startValue and duration are used.
        public override void EvaluateAndApply(SpiralOptions options, Tween t, bool isRelative,
            DOGetter<Vector3> getter, DOSetter<Vector3> setter, float elapsed, Vector3 startValue,
            Vector3 changeValue, float duration, bool usingInversePosition, int newCompletedSteps,
            UpdateNotice updateNotice)
        {
            if (usingInversePosition) elapsed = duration - elapsed;
            float eased = EaseManager.Evaluate(t, elapsed, duration, DOTween.defaultEaseOvershootOrAmplitude,
                DOTween.defaultEasePeriod);
            float radiusFactor = options.mode == SpiralMode.ExpandThenContract ? Mathf.Sin(eased * Mathf.PI) : eased;
            float angle = elapsed * options.frequency * RadiansPerTurn;
            float radius = options.speed * radiusFactor;
            Vector3 local = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, options.depth * eased);
            Vector3 pos = startValue + options.axisQ * local;
            if (options.snapping) pos = new Vector3(Mathf.Round(pos.x), Mathf.Round(pos.y), Mathf.Round(pos.z));
            setter(pos);
        }
    }
}
