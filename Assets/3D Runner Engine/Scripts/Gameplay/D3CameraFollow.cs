using UnityEngine;
using System.Collections;

[System.Serializable]
public class D3CameraFollow : MonoBehaviour
{
    [HideInInspector] public Transform target;   // Target to follow
    [HideInInspector] public float angle = 15f;  // Angle camera
    [HideInInspector] public float distance = -4f; // Distance target
    [HideInInspector] public float height = 2.5f;  // Height camera

    private Vector3 posCamera;
    private Vector3 angleCam;
    private bool shake;

    public static D3CameraFollow instace;

    public static D3CameraFollow Instance => instace;

    private Transform _tr;

    private void Awake()
    {
        _tr = transform;
    }

    void Start()
    {
        instace = this;
    }

    private void FixedUpdate()
    {
        if (_tr.position.y < 3f)
        {
            _tr.position = new Vector3(_tr.position.x, 2f, _tr.position.z);
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (shake) return;

        if (target.position.z >= 0f)
        {
            posCamera.x = Mathf.Lerp(posCamera.x, target.position.x, 5f * Time.deltaTime);

            if (target.position.y >= 0f)
            {
                posCamera.y = Mathf.Lerp(posCamera.y, target.position.y + height, 5f * Time.deltaTime);
            }
            else
            {
                posCamera.y = Mathf.Lerp(posCamera.y, 1f + height, 5f * Time.deltaTime);
            }

            posCamera.z = Mathf.Lerp(posCamera.z, target.position.z + distance, D3GameAttribute.gameAttribute.speed);

            _tr.position = posCamera;

            angleCam.x = angle;
            angleCam.y = Mathf.Lerp(angleCam.y, 0f, 1f * Time.deltaTime);
            angleCam.z = _tr.eulerAngles.z;

            _tr.eulerAngles = Vector3.Lerp(_tr.eulerAngles, angleCam, 1f * Time.deltaTime);
        }
        else
        {
            if (D3PatternSystem.instance != null && D3PatternSystem.instance.loadingComplete == true)
            {
                Vector3 dummy = Vector3.zero;

                posCamera.x = Mathf.Lerp(posCamera.x, 0f, 5f * Time.deltaTime);
                posCamera.y = Mathf.Lerp(posCamera.y, dummy.y + height, 5f * Time.deltaTime);
                posCamera.z = dummy.z + distance;

                _tr.position = posCamera;

                angleCam.x = angle;
                angleCam.y = _tr.eulerAngles.y;
                angleCam.z = _tr.eulerAngles.z;
                _tr.eulerAngles = angleCam;
            }
        }
    }

    public void Reset()
    {
        shake = false;

        Vector3 dummy = Vector3.zero;
        posCamera.x = 0f;
        posCamera.y = dummy.y + height;
        posCamera.z = dummy.z + distance;

        _tr.position = posCamera;

        angleCam.x = angle;
        angleCam.y = _tr.eulerAngles.y;
        angleCam.z = _tr.eulerAngles.z;
        _tr.eulerAngles = angleCam;
    }

    public void ActiveShake()
    {
        if (!gameObject.activeInHierarchy) return;
        if (target == null) return;

        shake = true;
        StartCoroutine(ShakeCamera());
    }

    IEnumerator ShakeCamera()
    {
        float count = 0f;
        Vector3 pos = Vector3.zero;

        while (count <= 0.2f)
        {
            count += 1f * Time.smoothDeltaTime;

            pos.x = _tr.position.x + Random.Range(-0.02f, 0.02f);
            pos.y = (target != null ? target.position.y : 0f) + height; 
            pos.z = (target != null ? target.position.z : 0f) + distance;

            _tr.position = pos;
            yield return null;
        }

        _tr.position = posCamera;

        posCamera.x = _tr.position.x;
        posCamera.y = (target != null ? target.position.y : 0f) + height;
        posCamera.z = (target != null ? target.position.z : 0f) + distance;

        _tr.position = posCamera;

        angleCam.x = angle;
        angleCam.y = _tr.eulerAngles.y;
        angleCam.z = _tr.eulerAngles.z;
        _tr.eulerAngles = angleCam;

        shake = false;
    }
}
