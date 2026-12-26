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
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.OnScreen;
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
        private bool isScrollRect;
        private bool addedScrollListener;

        [HideFromIl2Cpp]
        public event Action OnSubmit;
        [HideFromIl2Cpp]

        public event Action OnScroll;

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
                if (scrollRect != null)
                {
                    MelonLogger.Msg(gameObject.name + " is scrollrect ");
                    isScrollRect = true;
                }
                scrollRect ??= GetComponentInParent<ScrollRect>();

                if (scrollRect != null)
                {
                    if (!isScrollRect)
                    {
                        MelonLogger.Msg(gameObject.name + " adding listener to " + scrollRect.name);
                        scrollRect.GetComponent<UIElement>().OnScroll += UpdateColliderForScrollRect;
                        addedScrollListener = true;
                    }
                    //MelonLogger.Msg(gameObject.name + " found scrollrect" + scrollRect.name);
                    UpdateColliderForScrollRect();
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

        private void UpdateColliderForScrollRect()
        {
            if (WasCollected || !enabled || isScrollRect || !gameObject.activeInHierarchy)
            {
                return;
            }

            partialVisible = false;

            //scrollrect contentbounds remembers where we are
            //scrollrect.rect is the total size of the dropdown rect.
            //scrollrect.content position is how fare we scrolled. so everything whose lower position is smaller than that localposition.y ->

            if (scrollRect.vertical)
            {
                var scrollPos = scrollRect.content.offsetMin.y; //for example -688, depends on how far you scrolled.its the cutoff for upper end, but negative
                float rectTop = rect.offsetMax.y;
                float rectBottom = rect.offsetMin.y;
                float viewPortSizeY = scrollRect.m_Rect.sizeDelta.y; // 400 for example
                const int leeway = 10;
                if (scrollPos + rectBottom > -leeway) // we are completely outside above
                {
                    MelonLogger.Msg($"{name} out the top -> {scrollPos} + {rectBottom} = {scrollPos + rectBottom}");
                    collider.gameObject.SetActive(false);
                }
                else if (scrollPos + rectTop > -leeway) //partial clipped at the top
                {
                    MelonLogger.Msg($"{name} partial out the top -> {scrollPos} + {rectTop} = {scrollPos + rectTop}");
                    partialVisible = true;
                    colliderRoot.localScale = new(rect.sizeDelta.x, rect.sizeDelta.y - (scrollPos + rectTop), depth);
                    colliderRoot.localPosition = new(0, (scrollPos + rectTop), -depth / 2);
                    collider.gameObject.SetActive(true);
                }
                else if (scrollPos + rectTop < -leeway && scrollPos + viewPortSizeY + rectBottom > -leeway) // fully visible
                {
                    MelonLogger.Msg($"{name} fully inside-> {rectTop} + {rectBottom} = {scrollPos + rectTop} | {scrollPos} + {viewPortSizeY} + {rectBottom} = {scrollPos + viewPortSizeY + rectBottom}");
                    colliderRoot.localScale = new(rect.sizeDelta.x, rect.sizeDelta.y, depth);
                    colliderRoot.localPosition = new(0, 0, -depth / 2);
                    collider.gameObject.SetActive(true);
                }
                else if (scrollPos + viewPortSizeY + rectTop > -leeway) // partial clipped at the bottom
                {
                    MelonLogger.Msg($"{name} partial out the bottom ->{scrollPos} + {viewPortSizeY} + {rectTop} = {scrollPos + viewPortSizeY + rectTop}");
                    partialVisible = true;
                    float remainingY = (viewPortSizeY + scrollPos + rectTop) + leeway;
                    colliderRoot.localScale = new(rect.sizeDelta.x, remainingY / 2, depth);
                    colliderRoot.localPosition = new(0, 0, -depth / 2);
                    collider.gameObject.SetActive(true);
                }
                else //fully out the bottom
                {
                    MelonLogger.Msg($"{name} out the bottom -> {scrollPos} + {viewPortSizeY} + {rectTop} = {scrollPos + viewPortSizeY + rectTop}");
                    collider.gameObject.SetActive(false);
                }
            }
            else
            {
                //todo do the same for horizontal, but thats only used once in the customizer.
            }
            if (isDropDownElement)
            {
                var upperRect = rect;
                while (colliderRoot.localScale.x <= 0)
                {
                    upperRect = upperRect.parent.GetComponent<RectTransform>();
                    colliderRoot.localScale = new(upperRect.sizeDelta.x, colliderRoot.localScale.y, depth);
                }
            }
        }

        public void UpdateScroll()
        {
            //MelonLogger.Msg("Move in pause, trying to scroll with left hand");
            var ScrollAmount = SteamVRActions.hpvr_Scroll.axis * 3 * Time.fixedUnscaledDeltaTime;
            //MelonLogger.Msg("scroll by " + ScrollAmount);
            if (!(scrollRect?.gameObject.activeInHierarchy ?? false))
            {
                return;
            }

            if (scrollRect == null || !scrollRect.enabled)
            {
                return;
            }

            //MelonLogger.Msg("canvas " + canvas.name + "/" + canvas.transform.parent.name + " enabled");
            //MelonLogger.Msg("founds scrollview, scrolling");
            //MelonLogger.Msg("current pos: " + scrollRect.verticalNormalizedPosition);
            //MelonLogger.Msg("new pos: " + scrollRect.verticalNormalizedPosition + ScrollAmount);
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
            if (isScrollRect)
            {
                OnScroll.Invoke();
            }
            else
            {
                scrollRect.GetComponent<UIElement>().OnScroll.Invoke();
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
                    //MelonLogger.Msg($"{name} scrolling");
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
            var scaledAxis = SteamVRActions.hpvr_Scroll.axis * 1.3f * Time.fixedUnscaledDeltaTime;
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
                        canvas.transform.localPosition = new(canvas.transform.localPosition.x, canvas.transform.localPosition.y, -5);
                    }
                    scrollRect = GetComponentInParent<ScrollRect>();
                    if (scrollRect != null)
                    {
                        //MelonLogger.Msg(gameObject.name + " found scrollrect" + scrollRect.name);
                        UpdateColliderForScrollRect();
                    }
                }
            }

            if (scrollRect != null && !addedScrollListener && !isScrollRect)
            {
                addedScrollListener = true;
                MelonLogger.Msg(gameObject.name + " adding listener to " + scrollRect.name);
                scrollRect.GetComponent<UIElement>().OnScroll += UpdateColliderForScrollRect;
            }
            //positionis not needed
        }
    }
}