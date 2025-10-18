using UnityEngine;
using Mirror;

public class MirrorVRFaceController : NetworkBehaviour
{
    [SerializeField] private Material eyeMaterial;
    [SerializeField] private Material mouthMaterial;
    [SerializeField] private string targetTag = "LookTarget";
    
    [Header("Eye Textures")]
    [SerializeField] private Texture2D eyeCenterTexture;
    [SerializeField] private Texture2D eyeUpTexture;
    [SerializeField] private Texture2D eyeDownTexture;
    [SerializeField] private Texture2D eyeLeftTexture;
    [SerializeField] private Texture2D eyeRightTexture;
    [SerializeField] private float lookThreshold = 0.3f;
    [SerializeField] private bool useWorldSpace = false;
    [SerializeField] private bool flipHorizontal = false;
    [SerializeField] private bool flipVertical = false;
    
    [Header("Mouth Textures")]
    [SerializeField] private Texture2D mouthClosedTexture;
    [SerializeField] private Texture2D mouthHalfOpenTexture;
    [SerializeField] private Texture2D mouthOpenTexture;
    [SerializeField] private Texture2D mouthWideOpenTexture;
    [SerializeField] private float quietThreshold = 0.01f;
    [SerializeField] private float loudThreshold = 0.05f;
    [SerializeField] private float veryLoudThreshold = 0.1f;
    [SerializeField] private float smoothSpeed = 10f;
    
    private Transform targetObject;
    private Texture2D currentEyeTexture;
    private Texture2D currentMouthTexture;
    private float currentVolume;
    private float smoothedVolume;
    
    private AudioClip microphoneClip;
    private string microphoneDevice;
    private int sampleWindow = 128;
    
    [SyncVar(hook = nameof(OnEyeTextureChanged))]
    private int syncedEyeTextureIndex = 0;
    
    [SyncVar(hook = nameof(OnMouthTextureChanged))]
    private int syncedMouthTextureIndex = 0;
    
    void Start()
    {
        FindTargetByTag();
        
        if (isLocalPlayer)
        {
            if (Microphone.devices.Length > 0)
            {
                microphoneDevice = Microphone.devices[0];
                microphoneClip = Microphone.Start(microphoneDevice, true, 1, 44100);
            }
        }
        
        ApplyEyeTexture(syncedEyeTextureIndex);
        ApplyMouthTexture(syncedMouthTextureIndex);
    }
    
    void Update()
    {
        if (isLocalPlayer)
        {
            if (targetObject == null)
            {
                FindTargetByTag();
            }
            
            UpdateEyes();
            UpdateMouth();
        }
    }
    
    void FindTargetByTag()
    {
        GameObject target = GameObject.FindGameObjectWithTag(targetTag);
        if (target != null)
        {
            targetObject = target.transform;
        }
    }
    
    void UpdateEyes()
    {
        if (targetObject != null && eyeMaterial != null)
        {
            Vector3 directionToTarget = (targetObject.position - transform.position).normalized;
            Vector3 localDirection;
            
            if (useWorldSpace)
            {
                localDirection = directionToTarget;
            }
            else
            {
                localDirection = transform.InverseTransformDirection(directionToTarget);
            }
            
            Texture2D newTexture = GetEyeTextureFromDirection(localDirection);
            int newIndex = GetTextureIndex(newTexture, true);
            
            if (newIndex != syncedEyeTextureIndex && newTexture != null)
            {
                CmdUpdateEyeTexture(newIndex);
            }
        }
    }
    
    void UpdateMouth()
    {
        if (mouthMaterial == null || microphoneClip == null)
            return;
        
        currentVolume = GetMicrophoneVolume();
        smoothedVolume = Mathf.Lerp(smoothedVolume, currentVolume, Time.deltaTime * smoothSpeed);
        
        Texture2D newMouthTexture = GetMouthTextureFromVolume(smoothedVolume);
        int newIndex = GetTextureIndex(newMouthTexture, false);
        
        if (newIndex != syncedMouthTextureIndex && newMouthTexture != null)
        {
            CmdUpdateMouthTexture(newIndex);
        }
    }
    
    [Command]
    void CmdUpdateEyeTexture(int textureIndex)
    {
        syncedEyeTextureIndex = textureIndex;
    }
    
    [Command]
    void CmdUpdateMouthTexture(int textureIndex)
    {
        syncedMouthTextureIndex = textureIndex;
    }
    
    void OnEyeTextureChanged(int oldIndex, int newIndex)
    {
        ApplyEyeTexture(newIndex);
    }
    
    void OnMouthTextureChanged(int oldIndex, int newIndex)
    {
        ApplyMouthTexture(newIndex);
    }
    
    void ApplyEyeTexture(int index)
    {
        Texture2D newTexture = GetTextureFromIndex(index, true);
        if (newTexture != null && eyeMaterial != null)
        {
            eyeMaterial.SetTexture("_BaseMap", newTexture);
            currentEyeTexture = newTexture;
        }
    }
    
    void ApplyMouthTexture(int index)
    {
        Texture2D newTexture = GetTextureFromIndex(index, false);
        if (newTexture != null && mouthMaterial != null)
        {
            mouthMaterial.SetTexture("_BaseMap", newTexture);
            currentMouthTexture = newTexture;
        }
    }
    
    int GetTextureIndex(Texture2D texture, bool isEye)
    {
        if (isEye)
        {
            if (texture == eyeCenterTexture) return 0;
            if (texture == eyeUpTexture) return 1;
            if (texture == eyeDownTexture) return 2;
            if (texture == eyeLeftTexture) return 3;
            if (texture == eyeRightTexture) return 4;
        }
        else
        {
            if (texture == mouthClosedTexture) return 0;
            if (texture == mouthHalfOpenTexture) return 1;
            if (texture == mouthOpenTexture) return 2;
            if (texture == mouthWideOpenTexture) return 3;
        }
        return 0;
    }
    
    Texture2D GetTextureFromIndex(int index, bool isEye)
    {
        if (isEye)
        {
            switch (index)
            {
                case 0: return eyeCenterTexture;
                case 1: return eyeUpTexture;
                case 2: return eyeDownTexture;
                case 3: return eyeLeftTexture;
                case 4: return eyeRightTexture;
                default: return eyeCenterTexture;
            }
        }
        else
        {
            switch (index)
            {
                case 0: return mouthClosedTexture;
                case 1: return mouthHalfOpenTexture;
                case 2: return mouthOpenTexture;
                case 3: return mouthWideOpenTexture;
                default: return mouthClosedTexture;
            }
        }
    }
    
    Texture2D GetEyeTextureFromDirection(Vector3 localDir)
    {
        if (flipHorizontal)
        {
            localDir.x = -localDir.x;
        }
        
        if (flipVertical)
        {
            localDir.y = -localDir.y;
        }
        
        float horizontal = Mathf.Abs(localDir.x);
        float vertical = Mathf.Abs(localDir.y);
        
        if (horizontal > vertical)
        {
            if (localDir.x < -lookThreshold && eyeLeftTexture != null)
            {
                return eyeLeftTexture;
            }
            else if (localDir.x > lookThreshold && eyeRightTexture != null)
            {
                return eyeRightTexture;
            }
        }
        else
        {
            if (localDir.y > lookThreshold && eyeUpTexture != null)
            {
                return eyeUpTexture;
            }
            else if (localDir.y < -lookThreshold && eyeDownTexture != null)
            {
                return eyeDownTexture;
            }
        }
        
        return eyeCenterTexture;
    }
    
    Texture2D GetMouthTextureFromVolume(float volume)
    {
        if (volume < quietThreshold)
        {
            return mouthClosedTexture;
        }
        else if (volume < loudThreshold)
        {
            return mouthHalfOpenTexture;
        }
        else if (volume < veryLoudThreshold)
        {
            return mouthOpenTexture;
        }
        else
        {
            return mouthWideOpenTexture;
        }
    }
    
    float GetMicrophoneVolume()
    {
        int startPosition = Microphone.GetPosition(microphoneDevice) - sampleWindow;
        if (startPosition < 0)
            return 0;
        
        float[] samples = new float[sampleWindow];
        microphoneClip.GetData(samples, startPosition);
        
        float sum = 0;
        for (int i = 0; i < sampleWindow; i++)
        {
            sum += Mathf.Abs(samples[i]);
        }
        
        return sum / sampleWindow;
    }
    
    void OnDestroy()
    {
        if (isLocalPlayer && Microphone.IsRecording(microphoneDevice))
        {
            Microphone.End(microphoneDevice);
        }
    }
}