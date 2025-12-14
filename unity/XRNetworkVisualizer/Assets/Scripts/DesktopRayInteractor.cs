using UnityEngine;

public class DesktopRayInteractor : MonoBehaviour
{
    public Camera cam;
    public float maxDistance = 25f;

    private NodeSelectable current;

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            var sel = hit.collider.GetComponent<NodeSelectable>();
            if (sel != null)
            {
                if (current != sel)
                {
                    ClearCurrent();
                    current = sel;
                    current.HoverOn();
                }
                return;
            }
        }

        ClearCurrent();
    }

    void ClearCurrent()
    {
        if (current == null) return;
        current.HoverOff();
        current.SelectOff();
        current = null;
    }
}
