//======= Copyright (c) Valve Corporation, All rights reserved. ===============
//
// Purpose: Changes the pitch of this audio source based on a linear mapping
//			and a curve
//
//=============================================================================

using System;
using UnityEngine;

namespace Valve.VR.InteractionSystem
{
    //-------------------------------------------------------------------------
    [MelonLoader.RegisterTypeInIl2Cpp()]
    public class LinearAudioPitch : MonoBehaviour
    {
        public LinearAudioPitch(IntPtr value) : base(value) { }
        public LinearMapping linearMapping;
        public AnimationCurve pitchCurve;
        public float minPitch;
        public float maxPitch;
        public bool applyContinuously = true;

        private AudioSource audioSource;

        //-------------------------------------------------
        void Awake()
        {
            if (audioSource == null)
            {
                audioSource =this.GetComponent<AudioSource>();
            }

            if (linearMapping == null)
            {
                linearMapping =this.GetComponent<LinearMapping>();
            }
        }

        //-------------------------------------------------
        void Update()
        {
            if (applyContinuously)
            {
                Apply();
            }
        }

        //-------------------------------------------------
        private void Apply()
        {
            float y = pitchCurve.Evaluate(linearMapping.value);

            audioSource.pitch = Mathf.Lerp(minPitch, maxPitch, y);
        }
    }
}
