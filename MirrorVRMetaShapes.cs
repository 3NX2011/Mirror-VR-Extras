using UnityEngine;

namespace Mirror.VR
{
    public class MirrorVRMetaShapes : MonoBehaviour
    {
        public SkinnedMeshRenderer targetMesh;
        public string blendShapeName;
        public float sensitivity = 100f;
        public float smoothing = 5f;
        
        [Space]
        public string blinkBlendShapeName;
        public float minBlinkInterval = 2f;
        public float maxBlinkInterval = 6f;
        public float blinkSpeed = 15f;
        public float blinkDuration = 0.15f;
        
        private AudioClip microphoneClip;
        private string microphoneDevice;
        private float[] samples;
        private float currentVolume;
        private float targetVolume;
        private int blendShapeIndex = -1;
        
        private int blinkBlendShapeIndex = -1;
        private float nextBlinkTime;
        private float blinkTimer = 0f;
        private enum BlinkState { Idle, Closing, Opening }
        private BlinkState blinkState = BlinkState.Idle;
        private float blinkValue = 0f;

        private void Start()
        {
            if (targetMesh != null)
            {
                if (!string.IsNullOrEmpty(blendShapeName))
                {
                    blendShapeIndex = targetMesh.sharedMesh.GetBlendShapeIndex(blendShapeName);
                }
                
                if (!string.IsNullOrEmpty(blinkBlendShapeName))
                {
                    blinkBlendShapeIndex = targetMesh.sharedMesh.GetBlendShapeIndex(blinkBlendShapeName);
                    
                    if (blinkBlendShapeIndex != -1)
                    {
                        ScheduleNextBlink();
                    }
                }
            }

            if (Microphone.devices.Length > 0)
            {
                microphoneDevice = Microphone.devices[0];
                microphoneClip = Microphone.Start(microphoneDevice, true, 1, 44100);
                samples = new float[128];
            }
        }

        private void Update()
        {
            if (targetMesh == null) return;

            if (microphoneClip != null && blendShapeIndex != -1)
            {
                int microphonePosition = Microphone.GetPosition(microphoneDevice);
                if (microphonePosition > 0 && microphoneClip.channels > 0)
                {
                    microphoneClip.GetData(samples, microphonePosition - samples.Length);
                    
                    float sum = 0f;
                    for (int i = 0; i < samples.Length; i++)
                    {
                        sum += Mathf.Abs(samples[i]);
                    }
                    targetVolume = (sum / samples.Length) * sensitivity;
                }

                currentVolume = Mathf.Lerp(currentVolume, targetVolume, Time.deltaTime * smoothing);
                targetMesh.SetBlendShapeWeight(blendShapeIndex, Mathf.Clamp(currentVolume, 0f, 100f));
            }

            if (blinkBlendShapeIndex != -1)
            {
                HandleBlinking();
            }
        }

        private void HandleBlinking()
        {
            switch (blinkState)
            {
                case BlinkState.Idle:
                    if (Time.time >= nextBlinkTime)
                    {
                        blinkState = BlinkState.Closing;
                        blinkTimer = 0f;
                        
                        if (Random.value < 0.1f)
                        {
                            ScheduleDoubleBlink();
                        }
                    }
                    break;

                case BlinkState.Closing:
                    blinkTimer += Time.deltaTime;
                    blinkValue = Mathf.Lerp(0f, 100f, blinkTimer / (blinkDuration * 0.5f));
                    
                    if (blinkValue >= 100f)
                    {
                        blinkValue = 100f;
                        blinkState = BlinkState.Opening;
                        blinkTimer = 0f;
                    }
                    break;

                case BlinkState.Opening:
                    blinkTimer += Time.deltaTime;
                    blinkValue = Mathf.Lerp(100f, 0f, blinkTimer / (blinkDuration * 0.5f));
                    
                    if (blinkValue <= 0f)
                    {
                        blinkValue = 0f;
                        blinkState = BlinkState.Idle;
                        ScheduleNextBlink();
                    }
                    break;
            }

            targetMesh.SetBlendShapeWeight(blinkBlendShapeIndex, blinkValue);
        }

        private void ScheduleNextBlink()
        {
            float interval = Random.Range(minBlinkInterval, maxBlinkInterval);
            float variation = Random.Range(-0.5f, 0.5f);
            nextBlinkTime = Time.time + interval + variation;
        }

        private void ScheduleDoubleBlink()
        {
            nextBlinkTime = Time.time + (blinkDuration * 2f) + Random.Range(0.1f, 0.3f);
        }

        private void OnDestroy()
        {
            if (Microphone.IsRecording(microphoneDevice))
            {
                Microphone.End(microphoneDevice);
            }
        }
    }
}