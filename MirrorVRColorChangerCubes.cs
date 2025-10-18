using UnityEngine;
using Mirror.VR;

public class MirrorVRColorChangerCubes : MonoBehaviour
{
    [SerializeField] private Transform redCube;
    [SerializeField] private Transform greenCube;
    [SerializeField] private Transform blueCube;
    
    [SerializeField] private float minPosition = 0f;
    [SerializeField] private float maxPosition = 1f;
    [SerializeField] private bool useLocalPosition = true;
    [SerializeField] private Axis movementAxis = Axis.X;
    [SerializeField] private bool constrainMovement = true;
    [SerializeField] private bool keepRigidbodySettings = true;
    [SerializeField] private bool ignorePlayerCollision = true;
    
    [SerializeField] private Renderer previewRenderer;
    
    private Color currentColor;
    private Vector3 redStartPos;
    private Vector3 greenStartPos;
    private Vector3 blueStartPos;
    private Vector3 redStartScale;
    private Vector3 greenStartScale;
    private Vector3 blueStartScale;
    private Quaternion redStartRotation;
    private Quaternion greenStartRotation;
    private Quaternion blueStartRotation;
    
    public enum Axis { X, Y, Z }
    
    private void Start()
    {
        if (redCube == null)
            redCube = GameObject.Find("RedCube")?.transform;
        if (greenCube == null)
            greenCube = GameObject.Find("GreenCube")?.transform;
        if (blueCube == null)
            blueCube = GameObject.Find("BlueCube")?.transform;
        
        if (redCube != null)
        {
            redStartPos = useLocalPosition ? redCube.localPosition : redCube.position;
            redStartScale = redCube.localScale;
            redStartRotation = redCube.rotation;
            if (ignorePlayerCollision) SetupCubePhysics(redCube);
        }
        if (greenCube != null)
        {
            greenStartPos = useLocalPosition ? greenCube.localPosition : greenCube.position;
            greenStartScale = greenCube.localScale;
            greenStartRotation = greenCube.rotation;
            if (ignorePlayerCollision) SetupCubePhysics(greenCube);
        }
        if (blueCube != null)
        {
            blueStartPos = useLocalPosition ? blueCube.localPosition : blueCube.position;
            blueStartScale = blueCube.localScale;
            blueStartRotation = blueCube.rotation;
            if (ignorePlayerCollision) SetupCubePhysics(blueCube);
        }
        
        Color savedColor = LoadSavedColor();
        SetCubePositions(savedColor);
        UpdateColor();
    }
    
    private void SetupCubePhysics(Transform cube)
    {
        if (cube == null) return;
        
        Rigidbody rb = cube.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.mass = 0.1f;
            rb.linearDamping = 10f;
            rb.angularDamping = 10f;
        }
        
        Collider[] playerColliders = MirrorVRManager.instance.GetComponentsInChildren<Collider>();
        Collider cubeCollider = cube.GetComponent<Collider>();
        
        if (cubeCollider != null)
        {
            foreach (Collider playerCol in playerColliders)
            {
                if (playerCol != null)
                {
                    Physics.IgnoreCollision(cubeCollider, playerCol, true);
                }
            }
        }
    }
    
    private void Update()
    {
        if (keepRigidbodySettings)
        {
            ForceScale(redCube, redStartScale);
            ForceScale(greenCube, greenStartScale);
            ForceScale(blueCube, blueStartScale);
            
            ForceRotation(redCube, redStartRotation);
            ForceRotation(greenCube, greenStartRotation);
            ForceRotation(blueCube, blueStartRotation);
        }
        
        if (constrainMovement)
        {
            ConstrainCubeMovement(redCube, redStartPos, redStartScale);
            ConstrainCubeMovement(greenCube, greenStartPos, greenStartScale);
            ConstrainCubeMovement(blueCube, blueStartPos, blueStartScale);
        }
        
        UpdateColor();
    }
    
    private void LateUpdate()
    {
        if (keepRigidbodySettings)
        {
            ForceRigidbodySettings(redCube);
            ForceRigidbodySettings(greenCube);
            ForceRigidbodySettings(blueCube);
            
            ForceScale(redCube, redStartScale);
            ForceScale(greenCube, greenStartScale);
            ForceScale(blueCube, blueStartScale);
            
            ForceRotation(redCube, redStartRotation);
            ForceRotation(greenCube, greenStartRotation);
            ForceRotation(blueCube, blueStartRotation);
        }
    }
    
    private void ForceScale(Transform cube, Vector3 scale)
    {
        if (cube != null)
        {
            cube.localScale = scale;
        }
    }
    
    private void ForceRotation(Transform cube, Quaternion rotation)
    {
        if (cube != null)
        {
            cube.rotation = rotation;
        }
    }
    
    private void ForceRigidbodySettings(Transform cube)
    {
        if (cube == null) return;
        
        Rigidbody rb = cube.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        
        Collider col = cube.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }
    }
    
    private void ConstrainCubeMovement(Transform cube, Vector3 startPos, Vector3 startScale)
    {
        if (cube == null) return;
        
        cube.localScale = startScale;
        
        Vector3 currentPos = useLocalPosition ? cube.localPosition : cube.position;
        Vector3 constrainedPos = currentPos;
        
        float currentAxisValue = GetAxisValue(currentPos);
        float startAxisValue = GetAxisValue(startPos);
        float clampedValue = Mathf.Clamp(currentAxisValue, startAxisValue + minPosition, startAxisValue + maxPosition);
        
        switch (movementAxis)
        {
            case Axis.X:
                constrainedPos.x = clampedValue;
                constrainedPos.y = startPos.y;
                constrainedPos.z = startPos.z;
                break;
            case Axis.Y:
                constrainedPos.x = startPos.x;
                constrainedPos.y = clampedValue;
                constrainedPos.z = startPos.z;
                break;
            case Axis.Z:
                constrainedPos.x = startPos.x;
                constrainedPos.y = startPos.y;
                constrainedPos.z = clampedValue;
                break;
        }
        
        if (useLocalPosition)
            cube.localPosition = constrainedPos;
        else
            cube.position = constrainedPos;
    }
    
    private void UpdateColor()
    {
        float r = GetColorValueFromCube(redCube, redStartPos);
        float g = GetColorValueFromCube(greenCube, greenStartPos);
        float b = GetColorValueFromCube(blueCube, blueStartPos);
        
        currentColor = new Color(r, g, b, 1f);
        
        if (previewRenderer != null)
        {
            previewRenderer.material.color = currentColor;
        }
        
        MirrorVRManager.SetColor(currentColor);
        SaveColor();
    }
    
    private float GetColorValueFromCube(Transform cube, Vector3 startPos)
    {
        if (cube == null) return 0f;
        
        Vector3 currentPos = useLocalPosition ? cube.localPosition : cube.position;
        float axisValue = GetAxisValue(currentPos);
        float startAxisValue = GetAxisValue(startPos);
        
        float distance = axisValue - startAxisValue;
        float range = maxPosition - minPosition;
        
        return Mathf.Clamp01(distance / range);
    }
    
    private float GetAxisValue(Vector3 position)
    {
        switch (movementAxis)
        {
            case Axis.X: return position.x;
            case Axis.Y: return position.y;
            case Axis.Z: return position.z;
            default: return position.x;
        }
    }
    
    private void SetCubePositions(Color color)
    {
        if (redCube != null)
            SetCubePosition(redCube, redStartPos, color.r);
        if (greenCube != null)
            SetCubePosition(greenCube, greenStartPos, color.g);
        if (blueCube != null)
            SetCubePosition(blueCube, blueStartPos, color.b);
    }
    
    private void SetCubePosition(Transform cube, Vector3 startPos, float colorValue)
    {
        float range = maxPosition - minPosition;
        float offset = colorValue * range;
        
        Vector3 newPos = startPos;
        switch (movementAxis)
        {
            case Axis.X: newPos.x += offset; break;
            case Axis.Y: newPos.y += offset; break;
            case Axis.Z: newPos.z += offset; break;
        }
        
        if (useLocalPosition)
            cube.localPosition = newPos;
        else
            cube.position = newPos;
    }
    
    public Color GetCurrentColor()
    {
        return currentColor;
    }
    
    private void SaveColor()
    {
        PlayerPrefs.SetFloat("PlayerColor_R", currentColor.r);
        PlayerPrefs.SetFloat("PlayerColor_G", currentColor.g);
        PlayerPrefs.SetFloat("PlayerColor_B", currentColor.b);
        PlayerPrefs.Save();
    }
    
    private Color LoadSavedColor()
    {
        if (PlayerPrefs.HasKey("PlayerColor_R"))
        {
            return new Color(
                PlayerPrefs.GetFloat("PlayerColor_R"),
                PlayerPrefs.GetFloat("PlayerColor_G"),
                PlayerPrefs.GetFloat("PlayerColor_B"),
                1f
            );
        }
        
        return MirrorVRManager.instance.defaultColor;
    }
}
