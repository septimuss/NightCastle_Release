using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParallaxController : MonoBehaviour
{
    [System.Serializable]
    public class ParallaxLayer
    {
        public Transform layer;
        public float parallaxFactor;
    }

    public List<ParallaxLayer> parallaxLayers;
    public Transform cameraTransform;

    private Vector3 lastCameraPosition;

    private void Start()
    {
        lastCameraPosition = cameraTransform.position;
    }

    private void Update()
    {
        for (int i = 0; i < parallaxLayers.Count; i++)
        {
            Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;
            parallaxLayers[i].layer.position += new Vector3(deltaMovement.x * parallaxLayers[i].parallaxFactor, deltaMovement.y * parallaxLayers[i].parallaxFactor, 0);
        }
        lastCameraPosition = cameraTransform.position;
    }
}
