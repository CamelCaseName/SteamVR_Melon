//======= Copyright (c) Valve Corporation, All rights reserved. ===============
//
// Purpose: UIElement that responds to VR hands and generates UnityEvents
//
//=============================================================================

using Il2CppInterop.Runtime.Attributes;
using Il2CppTMPro;
using MelonLoader;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Valve.VR.InteractionSystem
{
    //-------------------------------------------------------------------------
    [RegisterTypeInIl2Cpp()]
    public class UIElement : MonoBehaviour
    {
        public UIElement(IntPtr L) : base(L) { }

        public float depth = 0.1f;
        public CustomEvents.UnityEventHand onHandClick = new();

        protected Hand currentHand;

        private Interactable interactable;
        private RectTransform rect;
        private Transform colliderRoot;
        public static readonly bool debugPlacements = true;
        public Canvas canvas;
        private BoxCollider collider;
        bool startedMove = false;
        private ScrollRect scrollRect;
        private Slider slider;
        int sliderChangeCounter = 0;
        bool isDropDownElement = false;
        public Dropdown dropdown { get; private set; }
        private Dropdown.DropdownItem dropDownItem;
        private TMP_Dropdown dropdown2;
        private bool partialVisible = false;
        [HideFromIl2Cpp]
        public event Action OnSubmit;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            try
            {
                canvas ??= this.GetComponent<Canvas>();
                canvas ??= GetComponentInParent<Canvas>();
                canvas ??= GetComponentInChildren<Canvas>();

                var BoxGO = new GameObject(name + "Collider");
                BoxGO.transform.parent = transform;
                BoxGO.layer = LayerMask.NameToLayer("UI");
                colliderRoot = BoxGO.transform;

                //if we are in a scrollbox or scrollview or whatever only enable if the item is visible, else hide completely or rescale to bounds
                collider = BoxGO.AddComponent<BoxCollider>();
                rect = this.GetComponent<RectTransform>();
                rect ??= GetComponentInChildren<RectTransform>();
                rect ??= GetComponentInParent<RectTransform>();
                //var transformedSize = canvas.transform.InverseTransformVector(new(rect.sizeDelta.x, rect.sizeDelta.y));
                //BoxGO.transform.localScale = new(transformedSize.magnitude, transformedSize.y, 0.1f);
                colliderRoot.localScale = new(rect.sizeDelta.x, rect.sizeDelta.y, depth);
                colliderRoot.localPosition = new(0, 0, -depth / 2);

                interactable = this.GetComponent<Interactable>();
                interactable.OnHandHoverBegin += OnHandHoverBegin;
                interactable.OnHandHoverEnd += OnHandHoverEnd;
                interactable.HandHoverUpdate += HandHoverUpdate;

                Button button = this.GetComponent<Button>();
                button?.onClick.AddListener(new Action(OnButtonClick));
                Toggle toggle = this.GetComponent<Toggle>();
                toggle?.onValueChanged.AddListener(new Action<bool>(OnToggleChange));
                slider = this.GetComponent<Slider>();
                slider?.onValueChanged.AddListener(new Action<float>(OnSliderChange));

                scrollRect = GetComponent<ScrollRect>();
                scrollRect ??= GetComponentInParent<ScrollRect>();
                scrollRect?.onValueChanged.AddListener((Action<Vector2>)(change =>
                {
                    //UpdateColliderForScrollRect(collider);
                }));

                if (scrollRect != null)
                {
                    MelonLogger.Msg(gameObject.name + " found scrollrect" + scrollRect.name);
                    //UpdateColliderForScrollRect(collider);
                }

                dropDownItem = this.GetComponent<Dropdown.DropdownItem>();
                //dropdown = this.GetComponent<Dropdown>();
                dropdown = GetComponentInParent<Dropdown>();
            }
            catch (Exception e)
            {
                MelonLogger.Error(name + ": " + e);
            }
        }

        public void SetDebugMesh(string prefabName)
        {
            //MelonLogger.Msg("creating debug material for " + name);
            //didnt work
            if (debugPlacements && collider is not null)
            {
                GameObject floor = GameObject.Find(prefabName);
                if (floor is not null)
                {
                    var render = floor.GetComponent<MeshRenderer>();
                    if (render is not null)
                    {
                        MelonLogger.Msg("created debug material for " + name);
                        Material m = new(render.material);
                        var mesh = collider.gameObject.AddComponent<MeshRenderer>();
                        mesh.material = m;
                        mesh.material.color = Color.red;
                        mesh.material.color.ColorWithAlpha(0.2f);
                    }
                }
            }
        }

        private void UpdateColliderForScrollRect(BoxCollider collider)
        {
            if (WasCollected || !enabled)
            {
                return;
            }

            partialVisible = false;
            var view = scrollRect.m_ViewBounds;
            var coll = collider.bounds;
            //item is fully visible
            if (view.Contains(coll.min) && view.Contains(coll.max))
            {
                colliderRoot.gameObject.SetActive(true);
            }
            //partially visible

            //todo if we are in a scrollview only have colliders for what is visible -> investigate more with explorer
            //we can surely get the world coords of the scrollview rect and then the coords of our ui element and decide based on that
            //todo test if the coordinates are all from the same origin/reference
            else if (view.Intersects(coll))
            {
                // The min and max points
                Vector3 min = new();
                Vector3 max = new();

                min.x = Mathf.Max(view.min.x, coll.min.x);
                min.y = Mathf.Max(view.min.y, coll.min.y);
                min.z = Mathf.Max(view.min.z, coll.min.z);

                max.x = Mathf.Min(view.max.x, coll.max.x);
                max.y = Mathf.Min(view.max.y, coll.max.y);
                max.z = Mathf.Min(view.max.z, coll.max.z);

                coll.SetMinMax(min, max);
                partialVisible = true;
                //set new collider bounds

                colliderRoot.gameObject.SetActive(true);
            }
            else
            {
                colliderRoot.gameObject.SetActive(false);
            }
        }

        public void UpdateScroll()
        {
            //MelonLogger.Msg("Move in pause, trying to scroll with left hand");
            var ScrollAmount = SteamVRActions.hpvr_Scroll.axis / 30;
            MelonLogger.Msg("scroll by " + ScrollAmount);
            if (!(scrollRect?.gameObject.activeInHierarchy ?? false))
            {
                return;
            }

            if (scrollRect == null || !scrollRect.enabled)
            {
                return;
            }

            MelonLogger.Msg("canvas " + canvas.name + "/" + canvas.transform.parent.name + " enabled");
            MelonLogger.Msg("founds scrollview, scrolling");
            MelonLogger.Msg("current pos: " + scrollRect.verticalNormalizedPosition);
            MelonLogger.Msg("new pos: " + scrollRect.verticalNormalizedPosition + ScrollAmount);
            if (scrollRect.horizontal && scrollRect.vertical)
            {
                //todo (later) check if this is even used
                scrollRect.SetHorizontalNormalizedPosition(scrollRect.horizontalNormalizedPosition + ScrollAmount);
                scrollRect.SetVerticalNormalizedPosition(scrollRect.verticalNormalizedPosition + ScrollAmount);
            }
            else if (scrollRect.vertical)
            {
                scrollRect.SetVerticalNormalizedPosition(scrollRect.verticalNormalizedPosition + ScrollAmount);
            }
            else if (scrollRect.horizontal)
            {
                scrollRect.SetHorizontalNormalizedPosition(scrollRect.horizontalNormalizedPosition + ScrollAmount);
            }
        }

        private void OnSliderChange(float obj)
        {
            if (!enabled)
            {
                return;
            }
            onHandClick.Send(currentHand);
        }

        private void OnToggleChange(bool obj)
        {
            if (!enabled)
            {
                return;
            }
            onHandClick.Send(currentHand);
        }

        //-------------------------------------------------
        private void OnHandHoverBegin(Hand hand, Vector2 position, bool poseIsValid)
        {
            if (!enabled)
            {
                return;
            }
            currentHand = hand;
            InputModule.Instance.HoverBegin(gameObject, position, poseIsValid);
        }

        //-------------------------------------------------
        private void OnHandHoverEnd(Hand hand)
        {
            if (!enabled)
            {
                return;
            }
            InputModule.Instance.HoverEnd(gameObject);
            currentHand = null;
        }

        //-------------------------------------------------
        private void HandHoverUpdate(Hand hand, Vector2 position, bool posIsValid)
        {
            if (!enabled || !posIsValid || hand.uiInteractAction == null)
            {
                return;
            }
            if (SteamVRActions.hpvr_Scroll.axis != 0)
            {
                if (scrollRect != null)
                {
                    MelonLogger.Msg($"{name} scrolling");
                    UpdateScroll();
                }
                else if (slider != null)
                {
                    //MelonLogger.Msg($"{name} sliding");
                    ScrollSlider();
                }
            }
            if (hand.uiInteractAction.GetStateUp(hand.handType))
            {
                //we get here correctly, but nothing happens. either unityexplorers fault or we need to just hook the internal bit where the action resides and call it ourselves...
                //it is unityexplorers fault because of its own input system
                MelonLogger.Msg("submitting " + gameObject.name);
                if (isDropDownElement)
                {
                    dropdown.OnSelectItem(dropDownItem.toggle);
                }
                else
                {
                    InputModule.Instance.Submit(gameObject);
                }
                OnSubmit?.Invoke();
            }
            else if (hand.uiInteractAction.GetState(hand.handType))
            {
                //MelonLogger.Msg("moving pressed pointer over " + gameObject.name);
                if (!startedMove)
                {
                    startedMove = true;
                    InputModule.Instance.PointerBeginPress(gameObject, position);
                }
                else
                {
                    InputModule.Instance.PointerPressedUpdate(gameObject, position);
                }
                //this gets calles, and we can set sliders to min or max. probably position needs to be scaled or transformed somehow
            }
            else
            {
                if (startedMove)
                {
                    startedMove = false;
                    InputModule.Instance.PointerEndPress(gameObject, position);
                }
                //InputModule.Instance.HoverUpdate(gameObject, position);
            }
        }

        private void ScrollSlider()
        {
            var scaledAxis = SteamVRActions.hpvr_Scroll.axis / 70;
            //MelonLogger.Msg($"{name} scaled axis {scaledAxis}");
            //if (!(slider?.gameObject.activeInHierarchy ?? false))
            //{
            //    return;
            //}

            if (slider == null || !slider.enabled)
            {
                return;
            }

            if (slider.wholeNumbers)
            {
                if (sliderChangeCounter == 0)
                {
                    slider.value -= Mathf.Sign(scaledAxis) * slider.stepSize;
                }
                sliderChangeCounter++;
                if (sliderChangeCounter > 6)
                {
                    sliderChangeCounter = 0;
                }
            }
            else
            {
                slider.normalizedValue -= scaledAxis;
            }
        }

        //-------------------------------------------------
        protected virtual void OnButtonClick()
        {
            if (!enabled)
            {
                return;
            }
            onHandClick.Send(currentHand);
        }

        protected void Update()
        {
            if (!enabled)
            {
                return;
            }
            if (canvas is null)
            {
                canvas ??= this.GetComponent<Canvas>();
                canvas ??= GetComponentInParent<Canvas>();
                canvas ??= GetComponentInChildren<Canvas>();
            }

            if (colliderRoot is null || colliderRoot?.gameObject is null)
            {
                return;
            }

            if (!colliderRoot.gameObject.active || partialVisible)
            {
                return;
            }

            if (rect is null)
            {
                return;
            }

            //update collider if needed
            if ((rect.sizeDelta.x != colliderRoot.localScale.x && rect.sizeDelta.x != 0) || rect.sizeDelta.y != colliderRoot.localScale.y || colliderRoot.localScale.z != depth)
            {
                colliderRoot.localScale = new(rect.sizeDelta.x, rect.sizeDelta.y, depth);
            }

            if (dropDownItem != null && dropdown == null)
            {
                dropdown = this.GetComponentInParent<Dropdown>();
                if (dropDownItem != null && dropdown != null)
                {
                    isDropDownElement = true;
                    //MelonLogger.Msg(gameObject.name + " found dropdown" + dropdown.name);
                    RectTransform upperRect = rect;
                    depth = 0.2f;
                    while (colliderRoot.localScale.x <= 0)
                    {
                        upperRect = upperRect.parent.GetComponent<RectTransform>();
                        colliderRoot.localScale = new(upperRect.sizeDelta.x, rect.sizeDelta.y, depth);
                    }
                    colliderRoot.localScale = new(upperRect.sizeDelta.x, rect.sizeDelta.y, depth);
                    var canvas = this.GetComponentInParent<Canvas>();
                    if (canvas != null)
                    {
                        canvas.sortingOrder = 0;
                    }
                }
            }
            //positionis not needed
        }
    }
}