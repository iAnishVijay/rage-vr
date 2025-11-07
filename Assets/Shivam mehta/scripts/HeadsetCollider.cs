using UnityEngine;

public class HeadsetColliderXR : MonoBehaviour
{
    public float headsetRadius = 0.15f;
    public LayerMask wallMask;
    public bool inGeometry { get; private set; }

    private SphereCollider sphere;

    void Awake()
    {
        sphere = gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = headsetRadius;
    }

    void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & wallMask) != 0)
        {
            inGeometry = true;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (((1 << other.gameObject.layer) & wallMask) != 0)
        {
            inGeometry = false;
        }
    }
}