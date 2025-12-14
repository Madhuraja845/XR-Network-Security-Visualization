using UnityEngine;

public class CameraFocusController : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Distances")]
    public float distance = 15f;
    public float minDistance = 2f;
    public float maxDistance = 40f;

    [Header("Speeds")]
    public float zoomSpeed = 10f;
    public float orbitSpeed = 140f;
    public float smoothMoveSpeed = 10f;
    public float smoothLookSpeed = 10f;

    [Header("Reset View")]
    public Vector3 defaultPosition = new Vector3(0, 5, -15);
    public Vector3 defaultLookAt = Vector3.zero;

    private Vector3 desiredPosition;
    private Quaternion desiredRotation;

    void Start()
    {
        // initialize default if not set
        if (defaultPosition == Vector3.zero)
            defaultPosition = transform.position;

        desiredPosition = transform.position;
        desiredRotation = transform.rotation;

        // start looking at center
        if (target == null)
        {
            GameObject center = new GameObject("CameraCenterTarget");
            center.transform.position = defaultLookAt;
            target = center.transform;
        }

        distance = Vector3.Distance(transform.position, target.position);
    }

    void Update()
    {
        // Reset
        if (Input.GetKeyDown(KeyCode.R))
        {
            target.position = defaultLookAt;
            desiredPosition = defaultPosition;
            desiredRotation = Quaternion.LookRotation((target.position - desiredPosition).normalized);
            return;
        }

        // Click to select node
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                target = hit.transform;

                // Keep current direction but adjust distance smoothly
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
            }
        }

        if (target == null) return;

        // Zoom
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            distance -= scroll * zoomSpeed;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }

        // Orbit (Right mouse drag)
        if (Input.GetMouseButton(1))
        {
            float mx = Input.GetAxis("Mouse X");
            float my = Input.GetAxis("Mouse Y");

            transform.RotateAround(target.position, Vector3.up, mx * orbitSpeed * Time.deltaTime);
            transform.RotateAround(target.position, transform.right, -my * orbitSpeed * Time.deltaTime);
        }

        // Desired camera position = current direction * distance
        Vector3 dir = (transform.position - target.position).normalized;
        desiredPosition = target.position + dir * distance;
        desiredRotation = Quaternion.LookRotation((target.position - desiredPosition).normalized);

        // Smooth move + smooth look
        transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * smoothMoveSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, Time.deltaTime * smoothLookSpeed);
    }
}
