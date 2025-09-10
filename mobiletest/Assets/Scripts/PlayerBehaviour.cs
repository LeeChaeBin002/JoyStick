using System.ComponentModel.Design.Serialization;
using UnityEngine;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.TouchPhase;

/// <summary> 
/// Responsible for moving the player automatically and 
/// reciving input. 
/// </summary> 
[RequireComponent(typeof(Rigidbody))]
public class PlayerBehaviour : MonoBehaviour
{
    /// <summary> 
    /// A reference to the Rigidbody component 
    /// </summary> 
    private Rigidbody rb;

    [Tooltip("How fast the ball moves left/right")]
    public float dodgeSpeed = 5;

    [Tooltip("How fast the ball moves forwards automatically")]
    [Range(0, 10)]
    public float rollSpeed = 5;

    public float minSwipeDistance = 0.25f; // Inch
    public float maxSwipeTime = 0.25f; // Second

    private float minSwipeDistancePixels;

    private int fingerId = -1;

    private Vector2 fingerTouchStartPosition;
    private float fingerTouchStartTime;

    public float sweepDistance = 1f;

    public VirtualJoystick joystick;



    // Start is called before the first frame update
    void Start()
    {

#if DEF_DEV
       Debug.unityLogger.logEnabled = false;
#endif


        // Get access to our Rigidbody component 
        rb = GetComponent<Rigidbody>();

        minSwipeDistancePixels = minSwipeDistance * Screen.dpi;
    }

    public float zoomSpeed = 1f;

    private void Update()
    {
        //
        foreach (Touch touch in Input.touches)
        {
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    if (fingerId == -1)
                    {
                        fingerId = touch.fingerId;
                        fingerTouchStartPosition = touch.position;
                        fingerTouchStartTime = Time.time;
                    }
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:

                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (fingerId == touch.fingerId)
                    {
                        float distance = Vector2.Distance(touch.position, fingerTouchStartPosition);
                        float time = Time.time - fingerTouchStartTime;
                        if (distance > minSwipeDistancePixels && time < maxSwipeTime)
                        {
                            Vector2 direction = touch.position - fingerTouchStartPosition;
                            direction.Normalize();
                            Vector3 direction3 = direction.x > 0f ? Vector3.right : Vector3.left;
                            if (!rb.SweepTest(direction3, out RaycastHit hit, sweepDistance))
                            {
                                rb.MovePosition(rb.position + direction3 * sweepDistance);
                            }
                        }
                        fingerId = -1;
                        fingerTouchStartPosition = Vector2.zero;
                        fingerTouchStartTime = 0f;
                    }
                    break;
            }
        }

        if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            Vector2 touch0Prev = touch0.position - touch0.deltaPosition;
            Vector2 touch1Prev = touch1.position - touch1.deltaPosition;

            float prevDistance = Vector2.Distance(touch0Prev, touch1Prev);
            float currDistacne = Vector2.Distance(touch0.position, touch1.position);

            float delta = (currDistacne - prevDistance) / Screen.dpi;
            delta *= Time.deltaTime * zoomSpeed;

            var current = transform.localScale.x;
            current += delta;
            current = Mathf.Clamp(current, 0.5f, 3f);
            transform.localScale = Vector3.one * current;
        }


        // 
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            var ray = Camera.main.ScreenPointToRay(touch.position);
            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, ~0,
                QueryTriggerInteraction.Ignore))
            {
                hit.collider.SendMessage(
                    "OnTouched", SendMessageOptions.DontRequireReceiver);
            }
        }
    }

    /// <summary>
    /// FixedUpdate is called at a fixed framerate and is a prime place to put
    /// Anything based on time.
    /// </summary>
    void FixedUpdate()
    {

        var horizontalSpeed = 0f;
#if UNITY_EDITOR
        // Check if we're moving to the side 
        horizontalSpeed = Input.GetAxis("Horizontal") * dodgeSpeed;
#endif

#if UNITY_ANDROID || UNITY_IOS
        //horizontalSpeed = Input.acceleration.x * dodgeSpeed;

        //if (Input.touchCount == 1)
        //{
        //    Touch touch = Input.GetTouch(0);
        //    var viewportPos = Camera.main.ScreenToViewportPoint(touch.position);
        //    horizontalSpeed = viewportPos.x < 0.5 ? -1f : 1f;
        //    horizontalSpeed *= dodgeSpeed;
        //}
        horizontalSpeed = joystick.Input.x * dodgeSpeed;
#endif
        rb.AddForce(horizontalSpeed, 0, rollSpeed);
    }
}