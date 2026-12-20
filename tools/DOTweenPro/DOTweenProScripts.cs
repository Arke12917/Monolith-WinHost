// Replacement for DOTweenPro.Scripts.dll in the PC build (Monolith-WinHost). See DOTweenPro.cs for why the stub had to go.
// Holds DOTweenAnimation (the "DOTween Animation" component the game puts on UI and scene objects), the IsSameOrSubclassOf
// helper and the DOSpiral shortcuts. Behaviour follows the documented DOTween Pro DOTweenAnimation: the tween is created in
// Awake (or Start for "move to a transform" tweens), grouped under the target GameObject, and every DO* playback call
// addresses all tweens of that GameObject.
using System;
using System.Collections.Generic;
using DG.Tweening.Core;
using DG.Tweening.Plugins;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DG.Tweening
{
    // The "DOTween Animation" component. Field names, types and enum values are serialized in the game's prefabs and
    // scenes and must never change; the Il2CppDumper stub is the reference and check_surface.cs compares against it.
    [AddComponentMenu("DOTween/DOTween Animation")]
    public class DOTweenAnimation : ABSAnimationComponent
    {
        // What the animation does to its target. Serialized as an int, so the numbers must match the stub exactly.
        public enum AnimationType
        {
            None = 0,
            Move = 1,
            LocalMove = 2,
            Rotate = 3,
            LocalRotate = 4,
            Scale = 5,
            Color = 6,
            Fade = 7,
            Text = 8,
            PunchPosition = 9,
            PunchRotation = 10,
            PunchScale = 11,
            ShakePosition = 12,
            ShakeRotation = 13,
            ShakeAnchorPos = 14,
            ShakeScale = 15,
            CameraAspect = 16,
            CameraBackgroundColor = 17,
            CameraFieldOfView = 18,
            CameraOrthoSize = 19,
            CameraPixelRect = 20,
            CameraRect = 21,
            UIWidthHeight = 22,
            FillAmount = 23
        }

        // The component type the animation targets. Serialized as an int, so the numbers must match the stub exactly.
        // The names are parsed from the target's type name by TypeToDOTargetType, so they must not be renamed either.
        public enum TargetType
        {
            Unset = 0,
            Camera = 1,
            CanvasGroup = 2,
            Image = 3,
            Light = 4,
            RectTransform = 5,
            Renderer = 6,
            SpriteRenderer = 7,
            Rigidbody = 8,
            Rigidbody2D = 9,
            Text = 10,
            Transform = 11,
            tk2dBaseSprite = 12,
            tk2dTextMesh = 13,
            TextMeshPro = 14,
            TextMeshProUGUI = 15
        }

        // Value of _playCount before DOPlayNext has played anything.
        private const int NoPlayCount = -1;

        // Raised by Reset, which Unity calls in the editor when the component is added. Never raised at runtime.
        public static event Action<DOTweenAnimation> OnReset;

        // Defaults below are the inspector defaults as recalled from DOTween Pro, not verified against its source; a prefab's
        // own serialized value always overrides them, so they only matter for a component added from code.

        // True when the target lives on this object. Serialized; on, because most animations target their own object.
        public bool targetIsSelf = true;
        // The object the target lives on when targetIsSelf is off. Serialized; null while targetIsSelf is on.
        public GameObject targetGO;
        // True when the tween is grouped under targetGO instead of this object. Serialized; on keeps group calls on the target.
        public bool tweenTargetIsTargetGO = true;
        // Seconds to wait before the tween starts. Serialized; 0 starts at once.
        public float delay;
        // Seconds the tween takes. Serialized; 1 is the recalled inspector default.
        public float duration = 1f;
        // Easing of the tween. Serialized; OutQuad is the recalled inspector default.
        public Ease easeType = Ease.OutQuad;
        // The curve used when easeType is Ease.INTERNAL_Custom. Serialized; the default is a straight 0 to 1 line (no easing).
        public AnimationCurve easeCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
        // What a repeat does when loops is more than 1. Serialized; Restart is DOTween's own default.
        public LoopType loopType = LoopType.Restart;
        // How many times the tween plays; -1 means forever. Serialized; 1 plays it once.
        public int loops = 1;
        // Optional id that DOPlayById and friends use to address the tween. Serialized; empty means no id.
        public string id = "";
        // Whether the end value is an offset from the start. Serialized; off means an absolute end value.
        public bool isRelative;
        // Whether the end value is where the tween starts and the current value is where it ends. Serialized; off is a normal tween.
        public bool isFrom;
        // Whether the tween ignores Time.timeScale. Serialized; off means it follows the game's time scale.
        public bool isIndependentUpdate;
        // Whether the tween is destroyed when it completes. Serialized; on is DOTween's own default.
        public bool autoKill = true;
        // Whether the tween is built automatically in Awake. Serialized; off means only CreateTween builds it.
        public bool autoGenerate = true;
        // Whether the component does anything at all. Serialized; on, a component is switched off only deliberately.
        public bool isActive = true;
        // Set by the editor when the component's settings pass validation. Serialized; off until then, so an unvalidated one is inert.
        public bool isValid;
        // The component the animation drives (a Transform, Image, CanvasGroup, ...). Serialized.
        public Component target;
        // What the animation does. Serialized; None does nothing.
        public AnimationType animationType;
        // The kind of component target is. Serialized; Unset means "work it out from target" (see TypeToDOTargetType).
        public TargetType targetType;
        // Overrides targetType when the inspector forces a type. Serialized; Unset means no override.
        public TargetType forcedTargetType;
        // Whether the tween plays as soon as it is created. Serialized; on, so a created animation runs.
        public bool autoPlay = true;
        // Whether a Move animation uses endValueTransform's position as its end value. Serialized; off uses endValueV3.
        public bool useTargetAsV3;
        // End value of float animations (fade, fill amount, camera field of view, uniform scale, ...). Serialized.
        public float endValueFloat;
        // End value of vector animations (move, rotate, scale, punch, shake). Serialized.
        public Vector3 endValueV3;
        // End value of the UI width and height animation. Serialized.
        public Vector2 endValueV2;
        // End value of colour animations. Serialized; opaque white is a neutral colour.
        public Color endValueColor = new Color(1f, 1f, 1f, 1f);
        // End value of text animations. Serialized; empty text.
        public string endValueString = "";
        // End value of camera rect animations. Serialized; an empty rect.
        public Rect endValueRect = new Rect(0f, 0f, 0f, 0f);
        // The transform a Move animation heads for when useTargetAsV3 is on. Serialized.
        public Transform endValueTransform;
        // First per-type flag: snapping for moves and punches, uniform scale for Scale, rich text for Text. Serialized.
        public bool optionalBool0;
        // Second per-type flag: fade out for shakes. Serialized.
        public bool optionalBool1;
        // Per-type float: elasticity for punches, randomness for shakes. Serialized.
        public float optionalFloat0;
        // Per-type int: vibrato for punches and shakes. Serialized.
        public int optionalInt0;
        // How rotations are interpolated. Serialized; Fast takes the shortest path.
        public RotateMode optionalRotationMode = RotateMode.Fast;
        // Scramble mode of text animations. Serialized; None writes the text without scrambling.
        public ScrambleMode optionalScrambleMode = ScrambleMode.None;
        // Custom scramble characters of text animations. Serialized.
        public string optionalString;
        // Set once Awake or Start has built the tween, so Start does not build it a second time.
        private bool _tweenAutoGenerationCalled;
        // Index of the last component DOPlayNext started on this object.
        private int _playCount = NoPlayCount;

        // Raises OnReset for the editor.
        private static void Dispatch_OnReset(DOTweenAnimation anim)
        {
            if (OnReset != null) OnReset(anim);
        }

        // Builds the tween when the object comes alive, unless the component is switched off or asks to be generated manually.
        // A "move to a transform" tween needs the other object's final position, so it waits for Start instead.
        private void Awake()
        {
            if (!isActive || !isValid || !autoGenerate) return;
            if (animationType == AnimationType.Move && useTargetAsV3) return;
            CreateTween();
            _tweenAutoGenerationCalled = true;
        }

        // Builds the tween that Awake postponed, once every object has had its Awake.
        private void Start()
        {
            if (_tweenAutoGenerationCalled || !isActive || !isValid || !autoGenerate) return;
            CreateTween();
            _tweenAutoGenerationCalled = true;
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

        // Rewinds the tween, then rebuilds it paused.
        public void RewindThenRecreateTween()
        {
            if (tween != null && tween.IsActive()) tween.Rewind();
            CreateTween(true, false);
        }

        // Rewinds the tween, then rebuilds it and plays it.
        public void RewindThenRecreateTweenAndPlay()
        {
            if (tween != null && tween.IsActive()) tween.Rewind();
            CreateTween(true, true);
        }

        // Rebuilds the tween paused.
        public void RecreateTween() { CreateTween(true, false); }

        // Rebuilds the tween and plays it.
        public void RecreateTweenAndPlay() { CreateTween(true, true); }

        // Builds the tween described by the serialized fields and stores it in `tween`.
        // regenerateIfExists kills and rebuilds a live tween instead of keeping it; andPlay false creates the tween paused.
        public void CreateTween(bool regenerateIfExists = false, bool andPlay = true)
        {
            if (!isValid) return;
            if (target == null)
            {
                Debug.LogWarning("DOTweenAnimation on " + gameObject.name + " has no target, so no tween was created.", gameObject);
                return;
            }
            if (!DiscardExistingTween(regenerateIfExists)) return;

            GameObject tweenGO = GetTweenGO();
            if (tweenGO == null) return;
            if (forcedTargetType != TargetType.Unset) targetType = forcedTargetType;
            if (targetType == TargetType.Unset) targetType = TypeToDOTargetType(target.GetType());

            Tween created = BuildTween(tweenGO);
            if (created == null) return;
            if (isFrom) ((Tweener)created).From(isRelative);
            else created.SetRelative(isRelative);

            tween = created;
            ApplyCommonSettings(created, GetTweenTarget(), delay, loops, loopType, autoKill, easeType, easeCurve, id,
                isIndependentUpdate, autoPlay, andPlay);
        }

        // Removes the tween that is already there. Returns false when a live tween must be kept (regenerate is off).
        private bool DiscardExistingTween(bool regenerateIfExists)
        {
            if (tween != null && tween.IsActive())
            {
                if (!regenerateIfExists) return false;
                tween.Kill();
            }
            tween = null;
            return true;
        }

        // Maps animationType to the DOTween call that builds it. Returns null when nothing can be built for this target.
        // tweenGO is the object the target lives on, used by the animations that act on its Transform.
        private Tween BuildTween(GameObject tweenGO)
        {
            switch (animationType)
            {
                case AnimationType.Move:
                    return CreateMoveTween();
                case AnimationType.LocalMove:
                    return tweenGO.transform.DOLocalMove(endValueV3, duration, optionalBool0);
                case AnimationType.Rotate:
                    return CreateRotateTween();
                case AnimationType.LocalRotate:
                    return tweenGO.transform.DOLocalRotate(endValueV3, duration, optionalRotationMode);
                case AnimationType.Scale:
                    return tweenGO.transform.DOScale(
                        optionalBool0 ? new Vector3(endValueFloat, endValueFloat, endValueFloat) : endValueV3, duration);
                case AnimationType.UIWidthHeight:
                    return ((RectTransform)target).DOSizeDelta(
                        optionalBool0 ? new Vector2(endValueFloat, endValueFloat) : endValueV2, duration);
                case AnimationType.Color:
                    isRelative = false;
                    return CreateColorTween();
                case AnimationType.Fade:
                    isRelative = false;
                    return CreateFadeTween();
                case AnimationType.Text:
                    return CreateTextTween();
                case AnimationType.PunchPosition:
                case AnimationType.PunchScale:
                case AnimationType.PunchRotation:
                    return CreatePunchTween(tweenGO);
                case AnimationType.ShakePosition:
                case AnimationType.ShakeAnchorPos:
                case AnimationType.ShakeScale:
                case AnimationType.ShakeRotation:
                    return CreateShakeTween(tweenGO);
                case AnimationType.FillAmount:
                    return ((Image)target).DOFillAmount(endValueFloat, duration);
                default:
                    return CreateCameraTween();
            }
        }

        // World-space move for the target's type. With useTargetAsV3 the end value is first read from endValueTransform.
        private Tween CreateMoveTween()
        {
            if (useTargetAsV3)
            {
                isRelative = false;
                if (endValueTransform == null) return null;
                if (targetType == TargetType.RectTransform)
                {
                    RectTransform endRect = endValueTransform as RectTransform;
                    if (endRect == null || target.GetType() != typeof(RectTransform)) return null;
                    endValueV3 = DOTweenModuleUI.Utils.SwitchToRectTransform(endRect, (RectTransform)target);
                }
                else endValueV3 = endValueTransform.position;
            }
            switch (targetType)
            {
                case TargetType.RectTransform:
                    return ((RectTransform)target).DOAnchorPos3D(endValueV3, duration, optionalBool0);
                case TargetType.Transform:
                    return ((Transform)target).DOMove(endValueV3, duration, optionalBool0);
                case TargetType.Rigidbody2D:
                    return ((Rigidbody2D)target).DOMove(endValueV3, duration, optionalBool0);
                case TargetType.Rigidbody:
                    return ((Rigidbody)target).DOMove(endValueV3, duration, optionalBool0);
            }
            return null;
        }

        // World-space rotation for the target's type.
        private Tween CreateRotateTween()
        {
            switch (targetType)
            {
                case TargetType.Transform:
                    return ((Transform)target).DORotate(endValueV3, duration, optionalRotationMode);
                case TargetType.Rigidbody2D:
                    return ((Rigidbody2D)target).DORotate(endValueFloat, duration);
                case TargetType.Rigidbody:
                    return ((Rigidbody)target).DORotate(endValueV3, duration, optionalRotationMode);
            }
            return null;
        }

        // Colour tween for the target's type. Returns null when that type cannot be tinted.
        private Tween CreateColorTween()
        {
            switch (targetType)
            {
                case TargetType.Renderer: return ((Renderer)target).material.DOColor(endValueColor, duration);
                case TargetType.Light: return ((Light)target).DOColor(endValueColor, duration);
                case TargetType.SpriteRenderer: return ((SpriteRenderer)target).DOColor(endValueColor, duration);
                case TargetType.Image: return ((Image)target).DOColor(endValueColor, duration);
                case TargetType.Text: return ((Text)target).DOColor(endValueColor, duration);
                case TargetType.Camera: return ((Camera)target).DOColor(endValueColor, duration);
                case TargetType.TextMeshPro:
                case TargetType.TextMeshProUGUI:
                    TMP_Text tmpText = (TMP_Text)target;
                    return DOTween.To(() => tmpText.color, x => tmpText.color = x, endValueColor, duration);
            }
            return null;
        }

        // Alpha tween for the target's type. Returns null when that type has no alpha.
        private Tween CreateFadeTween()
        {
            switch (targetType)
            {
                case TargetType.Renderer: return ((Renderer)target).material.DOFade(endValueFloat, duration);
                case TargetType.Light: return ((Light)target).DOIntensity(endValueFloat, duration);
                case TargetType.SpriteRenderer: return ((SpriteRenderer)target).DOFade(endValueFloat, duration);
                case TargetType.Image: return ((Image)target).DOFade(endValueFloat, duration);
                case TargetType.Text: return ((Text)target).DOFade(endValueFloat, duration);
                case TargetType.CanvasGroup: return ((CanvasGroup)target).DOFade(endValueFloat, duration);
                case TargetType.TextMeshPro:
                case TargetType.TextMeshProUGUI:
                    TMP_Text tmpText = (TMP_Text)target;
                    return DOTween.ToAlpha(() => tmpText.color, x => tmpText.color = x, endValueFloat, duration);
            }
            return null;
        }

        // Types the end text out, for a UI Text or a TextMeshPro text.
        private Tween CreateTextTween()
        {
            switch (targetType)
            {
                case TargetType.Text:
                    return ((Text)target).DOText(endValueString, duration, optionalBool0, optionalScrambleMode, optionalString);
                case TargetType.TextMeshPro:
                case TargetType.TextMeshProUGUI:
                    TMP_Text tmpText = (TMP_Text)target;
                    return DOTween.To(() => tmpText.text, x => tmpText.text = x, endValueString, duration)
                        .SetOptions(optionalBool0, optionalScrambleMode, optionalString);
            }
            return null;
        }

        // Punch (a quick move, scale or rotation that settles back) for the animation type.
        // tweenGO supplies the Transform that scale and rotation punches act on.
        private Tween CreatePunchTween(GameObject tweenGO)
        {
            switch (animationType)
            {
                case AnimationType.PunchPosition:
                    if (targetType == TargetType.RectTransform)
                        return ((RectTransform)target).DOPunchAnchorPos(endValueV3, duration, optionalInt0, optionalFloat0, optionalBool0);
                    if (targetType == TargetType.Transform)
                        return ((Transform)target).DOPunchPosition(endValueV3, duration, optionalInt0, optionalFloat0, optionalBool0);
                    return null;
                case AnimationType.PunchScale:
                    return tweenGO.transform.DOPunchScale(endValueV3, duration, optionalInt0, optionalFloat0);
                default:
                    return tweenGO.transform.DOPunchRotation(endValueV3, duration, optionalInt0, optionalFloat0);
            }
        }

        // Shake (random jitter that fades back to rest) for the animation type.
        // tweenGO supplies the Transform that scale and rotation shakes act on.
        private Tween CreateShakeTween(GameObject tweenGO)
        {
            switch (animationType)
            {
                case AnimationType.ShakePosition:
                    if (targetType == TargetType.RectTransform)
                        return ((RectTransform)target).DOShakeAnchorPos(duration, endValueV3, optionalInt0, optionalFloat0, optionalBool0, optionalBool1);
                    if (targetType == TargetType.Transform)
                        return ((Transform)target).DOShakePosition(duration, endValueV3, optionalInt0, optionalFloat0, optionalBool0, optionalBool1);
                    return null;
                case AnimationType.ShakeAnchorPos:
                    if (targetType != TargetType.RectTransform) return null;
                    return ((RectTransform)target).DOShakeAnchorPos(duration, endValueV3, optionalInt0, optionalFloat0, optionalBool0, optionalBool1);
                case AnimationType.ShakeScale:
                    return tweenGO.transform.DOShakeScale(duration, endValueV3, optionalInt0, optionalFloat0, optionalBool1);
                default:
                    return tweenGO.transform.DOShakeRotation(duration, endValueV3, optionalInt0, optionalFloat0, optionalBool1);
            }
        }

        // Camera animations (aspect, background colour, field of view, orthographic size, pixel rect, rect).
        // Returns null for an animation type that is not a camera one, which is how BuildTween reports "nothing to build".
        private Tween CreateCameraTween()
        {
            switch (animationType)
            {
                case AnimationType.CameraAspect: return ((Camera)target).DOAspect(endValueFloat, duration);
                case AnimationType.CameraBackgroundColor: return ((Camera)target).DOColor(endValueColor, duration);
                case AnimationType.CameraFieldOfView: return ((Camera)target).DOFieldOfView(endValueFloat, duration);
                case AnimationType.CameraOrthoSize: return ((Camera)target).DOOrthoSize(endValueFloat, duration);
                case AnimationType.CameraPixelRect: return ((Camera)target).DOPixelRect(endValueRect, duration);
                case AnimationType.CameraRect: return ((Camera)target).DORect(endValueRect, duration);
            }
            return null;
        }

        // Returns this component's tween in a list, the shape the game's calling code expects.
        public List<Tween> GetTweens()
        {
            List<Tween> result = new List<Tween>();
            result.Add(tween);
            return result;
        }

        // Re-points the animation at another component. Nothing changes when its type is not one the animation supports.
        // useTweenTargetGameObjectForGroupOperations groups the tween under the new target's object instead of this one.
        public void SetAnimationTarget(Component tweenTarget, bool useTweenTargetGameObjectForGroupOperations = true)
        {
            TargetType newType = TypeToDOTargetType(tweenTarget.GetType());
            if (newType == TargetType.Unset) return;
            target = tweenTarget;
            targetType = newType;
            forcedTargetType = newType;
            targetGO = tweenTarget.gameObject;
            targetIsSelf = tweenTarget.gameObject == gameObject;
            tweenTargetIsTargetGO = useTweenTargetGameObjectForGroupOperations;
        }

        // Plays the tweens grouped under this object. Every DO* call below addresses the whole group, as the original does.
        public override void DOPlay() { DOTween.Play(gameObject); }

        // Plays the tweens grouped under this object backwards.
        public override void DOPlayBackwards() { DOTween.PlayBackwards(gameObject); }

        // Plays the tweens grouped under this object forwards.
        public override void DOPlayForward() { DOTween.PlayForward(gameObject); }

        // Pauses the tweens grouped under this object.
        public override void DOPause() { DOTween.Pause(gameObject); }

        // Toggles pause on the tweens grouped under this object.
        public override void DOTogglePause() { DOTween.TogglePause(gameObject); }

        // Rewinds the tween of every DOTweenAnimation on this object, last first, so stacked animations unwind in order.
        public override void DORewind()
        {
            _playCount = NoPlayCount;
            DOTweenAnimation[] anims = GetComponents<DOTweenAnimation>();
            for (int i = anims.Length - 1; i > -1; --i)
            {
                Tween t = anims[i].tween;
                if (t != null && t.IsInitialized()) t.Rewind();
            }
        }

        // Restarts the tweens grouped under this object.
        public override void DORestart() { DORestart(false); }

        // Restarts the tweens grouped under this object. fromHere re-anchors a relative tween on the current position first.
        public override void DORestart(bool fromHere)
        {
            _playCount = NoPlayCount;
            if (tween == null) return;
            if (fromHere && isRelative) ReEvaluateRelativeTween();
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

        // Plays the tweens grouped under this object that carry the given id.
        public void DOPlayById(string id) { DOTween.Play(gameObject, id); }

        // Plays every tween in the scene that carries the given id.
        public void DOPlayAllById(string id) { DOTween.Play(id); }

        // Pauses every tween in the scene that carries the given id.
        public void DOPauseAllById(string id) { DOTween.Pause(id); }

        // Plays the tweens grouped under this object that carry the given id, backwards.
        public void DOPlayBackwardsById(string id) { DOTween.PlayBackwards(gameObject, id); }

        // Plays every tween in the scene that carries the given id, backwards.
        public void DOPlayBackwardsAllById(string id) { DOTween.PlayBackwards(id); }

        // Plays the tweens grouped under this object that carry the given id, forwards.
        public void DOPlayForwardById(string id) { DOTween.PlayForward(gameObject, id); }

        // Plays every tween in the scene that carries the given id, forwards.
        public void DOPlayForwardAllById(string id) { DOTween.PlayForward(id); }

        // Plays the next DOTweenAnimation on this object that has not played yet, in component order.
        public void DOPlayNext()
        {
            DOTweenAnimation[] anims = GetComponents<DOTweenAnimation>();
            while (_playCount < anims.Length - 1)
            {
                _playCount++;
                DOTweenAnimation anim = anims[_playCount];
                if (anim != null && anim.tween != null && !anim.tween.IsPlaying() && !anim.tween.IsComplete())
                {
                    anim.tween.Play();
                    break;
                }
            }
        }

        // Rewinds this object's tweens and plays the first one again.
        public void DORewindAndPlayNext()
        {
            _playCount = NoPlayCount;
            DOTween.Rewind(gameObject);
            DOPlayNext();
        }

        // Rewinds every tween in the scene that carries the given id.
        public void DORewindAllById(string id) { DOTween.Rewind(id); }

        // Restarts the tweens grouped under this object that carry the given id.
        public void DORestartById(string id)
        {
            _playCount = NoPlayCount;
            DOTween.Restart(gameObject, id);
        }

        // Restarts every tween in the scene that carries the given id.
        public void DORestartAllById(string id)
        {
            _playCount = NoPlayCount;
            DOTween.Restart(id);
        }

        // Kills the tweens grouped under this object that carry the given id.
        public void DOKillById(string id) { DOTween.Kill(gameObject, id); }

        // Kills every tween in the scene that carries the given id.
        public void DOKillAllById(string id) { DOTween.Kill(id); }

        // Maps a component type to the TargetType the inspector stores. Any "...Renderer" except SpriteRenderer is Renderer.
        // Throws for a type that is not in the enum, as the original does.
        public static TargetType TypeToDOTargetType(Type t)
        {
            string name = t.Name;
            if (name.IndexOf("Renderer") != -1 && name != "SpriteRenderer") name = "Renderer";
            return (TargetType)Enum.Parse(typeof(TargetType), name);
        }

        // Editor-only in the original (previews the tween in the scene view). There is no preview at runtime.
        public Tween CreateEditorPreview()
        {
            return null;
        }

        // Returns the object the target component lives on.
        public GameObject GetTweenGO()
        {
            return targetIsSelf ? gameObject : targetGO;
        }

        // Returns the object DOTween groups the tween under, which is what DOPlay and DOKill address.
        public GameObject GetTweenTarget()
        {
            return tweenTargetIsTargetGO ? GetTweenGO() : gameObject;
        }

        // A relative move is stored as an offset, so a restart "from here" re-anchors its end value on the current position.
        public void ReEvaluateRelativeTween()
        {
            if (!(tween is Tweener)) return;
            if (animationType == AnimationType.Move)
                ((Tweener)tween).ChangeEndValue(transform.position + endValueV3, true);
            else if (animationType == AnimationType.LocalMove)
                ((Tweener)tween).ChangeEndValue(transform.localPosition + endValueV3, true);
        }
    }

    // Extension helpers the game's code calls on components.
    public static class DOTweenAnimationExtensions
    {
        // True when the component is a T or a subclass of it.
        public static bool IsSameOrSubclassOf<T>(this Component t)
        {
            return t is T;
        }
    }

    // DOTween Pro shortcut methods.
    public static class DOTweenProShortcuts
    {
        // Moves a Transform's local position around its start point in a spiral (see SpiralPlugin).
        // axis is the spiral axis (null uses SpiralPlugin.DefaultDirection), mode the radius profile, speed the radius scale,
        // frequency the turns per second, depth the travel along the axis over the whole tween and snapping rounds positions.
        public static Tweener DOSpiral(this Transform target, float duration, Vector3? axis = null,
            SpiralMode mode = SpiralMode.Expand, float speed = 1f, float frequency = 10f, float depth = 0f,
            bool snapping = false)
        {
            if (duration <= 0f) return null;
            TweenerCore<Vector3, Vector3, SpiralOptions> t = DOTween.To(SpiralPlugin.Get(),
                () => target.localPosition, x => target.localPosition = x, axis ?? SpiralPlugin.DefaultDirection, duration);
            return ConfigureSpiral(t, target, mode, speed, frequency, depth, snapping);
        }

        // Same spiral for a Rigidbody's position, moved with MovePosition each step. Parameters as for the Transform version.
        public static Tweener DOSpiral(this Rigidbody target, float duration, Vector3? axis = null,
            SpiralMode mode = SpiralMode.Expand, float speed = 1f, float frequency = 10f, float depth = 0f,
            bool snapping = false)
        {
            if (duration <= 0f) return null;
            TweenerCore<Vector3, Vector3, SpiralOptions> t = DOTween.To(SpiralPlugin.Get(),
                () => target.position, x => target.MovePosition(x), axis ?? SpiralPlugin.DefaultDirection, duration);
            return ConfigureSpiral(t, target, mode, speed, frequency, depth, snapping);
        }

        // Stores the spiral settings in the tween's options and groups the tween under its target. Shared by both DOSpiral overloads.
        private static Tweener ConfigureSpiral(TweenerCore<Vector3, Vector3, SpiralOptions> t, object target,
            SpiralMode mode, float speed, float frequency, float depth, bool snapping)
        {
            t.SetTarget(target);
            t.plugOptions.mode = mode;
            t.plugOptions.speed = speed;
            t.plugOptions.frequency = frequency;
            t.plugOptions.depth = depth;
            t.plugOptions.snapping = snapping;
            return t;
        }
    }
}
