using UnityEngine;
using UnityEngine.UI;

public class RubezhPrototype : MonoBehaviour
{
    CharacterController controller;
    Camera playerCamera;
    Vector3 velocity;
    float yaw, pitch;
    float speed = 4.2f;
    float[] progress = new float[5];
    string status = "Захватывайте точки A–E";
    Text hud;
    Font font;
    const float CaptureRadius = 4.5f;

    void Start()
    {
        Application.targetFrameRate = 60;
        BuildWorld();
        BuildPlayer();
        BuildHud();
    }

    void Update()
    {
        if (controller == null) return;
        HandleLook();
        HandleMove();
        UpdateObjectives();
        UpdateHud();
    }

    void BuildWorld()
    {
        RenderSettings.ambientLight = new Color(.55f, .52f, .46f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.28f, .25f, .20f);
        RenderSettings.fogStartDistance = 22;
        RenderSettings.fogEndDistance = 65;

        MakeCube("Ground", new Vector3(0, -0.6f, 0), new Vector3(18, 1, 70),
            new Color(.30f, .25f, .18f));

        // Stylized trench walls and simple cover blocks; decorative only.
        for (int z = -28; z <= 28; z += 8)
        {
            MakeCube("Left trench wall", new Vector3(-4.2f, .5f, z),
                new Vector3(2, 2.2f, 8), new Color(.24f, .20f, .14f));
            MakeCube("Right trench wall", new Vector3(4.2f, .5f, z),
                new Vector3(2, 2.2f, 8), new Color(.24f, .20f, .14f));
            MakeCube("Sandbag cover", new Vector3(0, .15f, z + 3),
                new Vector3(2.8f, .6f, 1.2f), new Color(.48f, .39f, .25f));
        }

        for (int i = 0; i < 5; i++)
        {
            float z = -20 + i * 10;
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Capture point " + (char)('A' + i);
            marker.transform.position = new Vector3(0, .08f, z);
            marker.transform.localScale = new Vector3(2.3f, .08f, 2.3f);
            marker.GetComponent<Renderer>().material.color = new Color(.85f, .62f, .18f);
            ObjectiveTag tag = marker.AddComponent<ObjectiveTag>();
            tag.index = i;
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.name = "Marker " + (char)('A' + i);
            pole.transform.position = new Vector3(0, 1.2f, z);
            pole.transform.localScale = new Vector3(.12f, 2.4f, .12f);
            pole.GetComponent<Renderer>().material.color = Color.gray;
            GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flag.transform.position = new Vector3(.55f, 2.1f, z);
            flag.transform.localScale = new Vector3(1.1f, .55f, .08f);
            flag.GetComponent<Renderer>().material.color = new Color(.85f, .62f, .18f);
        }

        // A few low-poly scenery silhouettes.
        for (int i = 0; i < 10; i++)
        {
            float z = -26 + i * 5.7f;
            MakeCube("Distant earth mound", new Vector3((i % 2 == 0) ? -7 : 7, .5f, z),
                new Vector3(3, 2.5f, 4), new Color(.20f, .19f, .14f));
        }
    }

    void BuildPlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0, 1.2f, -30);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.7f;
        controller.radius = .35f;
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.transform.SetParent(player.transform);
        playerCamera.transform.localPosition = new Vector3(0, .55f, 0);
        playerCamera.fieldOfView = 75;
        yaw = 0;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void BuildHud()
    {
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        GameObject canvasObject = new GameObject("HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject textObject = new GameObject("Status");
        textObject.transform.SetParent(canvasObject.transform, false);
        hud = textObject.AddComponent<Text>();
        hud.font = font;
        hud.fontSize = 22;
        hud.color = Color.white;
        hud.alignment = TextAnchor.UpperCenter;
        hud.horizontalOverflow = HorizontalWrapMode.Wrap;
        RectTransform rect = hud.rectTransform;
        rect.anchorMin = new Vector2(.08f, .82f);
        rect.anchorMax = new Vector2(.92f, .98f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void HandleLook()
    {
        if (Input.GetMouseButton(0) && !Application.isMobilePlatform)
        {
            yaw += Input.GetAxis("Mouse X") * 2.2f;
            pitch -= Input.GetAxis("Mouse Y") * 2.2f;
        }

        if (Application.isMobilePlatform && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.position.x > Screen.width * .45f && t.phase == TouchPhase.Moved)
                {
                    yaw += t.deltaPosition.x * .12f;
                    pitch -= t.deltaPosition.y * .12f;
                }
            }
        }

        pitch = Mathf.Clamp(pitch, -75, 75);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    void HandleMove()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        if (Application.isMobilePlatform && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.position.x < Screen.width * .45f)
                {
                    Vector2 p = t.position;
                    x = Mathf.Clamp((p.x / (Screen.width * .45f) - .5f) * 2f, -1, 1);
                    z = Mathf.Clamp((p.y / Screen.height - .18f) * 2.2f, -1, 1);
                }
            }
        }

        Vector3 move = (transform.right * x + transform.forward * z);
        if (move.sqrMagnitude > 1) move.Normalize();
        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
        velocity.y += Physics.gravity.y * Time.deltaTime;
        controller.Move((move * speed + velocity) * Time.deltaTime);
    }

    void UpdateObjectives()
    {
        for (int i = 0; i < 5; i++)
        {
            float z = -20 + i * 10;
            float distance = Vector3.Distance(
                new Vector3(transform.position.x, 0, transform.position.z),
                new Vector3(0, 0, z));

            if (distance <= CaptureRadius && progress[i] < 100)
                progress[i] = Mathf.Min(100, progress[i] + 24 * Time.deltaTime);
        }
    }

    void UpdateHud()
    {
        int captured = 0;
        string line = "";
        for (int i = 0; i < 5; i++)
        {
            if (progress[i] >= 100) captured++;
            line += (char)('A' + i) + ": " + Mathf.RoundToInt(progress[i]) + "%   ";
        }
        status = "РУБЕЖ: ОКОПЫ   |   Точки: " + captured + "/5\n" + line +
                 "\nПередвижение: WASD / левый край экрана · Обзор: мышь / правая часть экрана";
        hud.text = status;
    }

    GameObject MakeCube(string objectName, Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objectName;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }
}

public class ObjectiveTag : MonoBehaviour
{
    public int index;
}
