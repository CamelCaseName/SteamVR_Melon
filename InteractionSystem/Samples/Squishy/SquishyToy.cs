using System;
using UnityEngine;

namespace Valve.VR.InteractionSystem.Sample
{
    [MelonLoader.RegisterTypeInIl2Cpp()]
    public class SquishyToy : MonoBehaviour
    {
        public SquishyToy(IntPtr value) : base(value) { }
        public Interactable interactable;
        public SkinnedMeshRenderer renderer;

        public bool affectMaterial = true;

        public SteamVRActionSingle gripSqueeze = SteamVRInput.GetAction<SteamVRActionSingle>("Squeeze");

        public SteamVRActionSingle pinchSqueeze = SteamVRInput.GetAction<SteamVRActionSingle>("Squeeze");

        private Rigidbody rigidbody;

        private void Start()
        {
            if (rigidbody == null)
            {
                rigidbody =this.GetComponent<Rigidbody>();
            }

            if (interactable == null)
            {
                interactable =this.GetComponent<Interactable>();
            }

            if (renderer == null)
            {
                renderer =this.GetComponent<SkinnedMeshRenderer>();
            }
        }

        private void Update()
        {
            float grip = 0;
            float pinch = 0;

            if (interactable.attachedToHand)
            {
                grip = gripSqueeze.GetAxis(interactable.attachedToHand.handType);
                pinch = pinchSqueeze.GetAxis(interactable.attachedToHand.handType);
            }

            renderer.SetBlendShapeWeight(0, Mathf.Lerp(renderer.GetBlendShapeWeight(0), grip * 100, Time.deltaTime * 10));

            if (renderer.sharedMesh.blendShapeCount > 1) // make sure there's a pinch blend shape
            {
                renderer.SetBlendShapeWeight(1, Mathf.Lerp(renderer.GetBlendShapeWeight(1), pinch * 100, Time.deltaTime * 10));
            }

            if (affectMaterial)
            {
                renderer.material.SetFloat("_Deform", Mathf.Pow(grip * 1f, 0.5f));
                if (renderer.material.HasProperty("_PinchDeform"))
                {
                    renderer.material.SetFloat("_PinchDeform", Mathf.Pow(pinch * 1f, 0.5f));
                }
            }
        }
    }
}