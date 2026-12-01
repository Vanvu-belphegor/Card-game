using UnityEngine;

public static class MouseUtil
{
    // KHÔNG gán Camera.main một lần lúc khởi tạo: biến static sống qua các lần nạp scene,
    // nên sau Chơi lại / Màn tiếp nó trỏ vào Camera của scene cũ đã bị hủy.
    private static Camera camera;

    private static Camera Cam
    {
        get
        {
            if (camera == null) camera = Camera.main;   // "== null" của Unity cũng đúng khi object đã bị hủy
            return camera;
        }
    }

    public static Vector3 GetMousePositionInWorldSpace(float zValue = 0f)
    {
        Camera cam = Cam;
        if (cam == null) return Vector3.zero;

        Plane dragPlane = new(cam.transform.forward, new Vector3(0, 0, zValue));
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (dragPlane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }
        return Vector3.zero;
    }
}