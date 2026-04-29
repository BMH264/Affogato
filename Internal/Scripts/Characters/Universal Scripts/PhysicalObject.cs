using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(BoxCollider2D))]
public class PhysicalObject : MonoBehaviour
{
    //Settings-----------------------------------------------------------------------------------------------------------------------------------------------
    [Header("Collision Management")]
    [SerializeField] private LayerMask collisionMask;
    private LayerMask[] collisionMaskArray = new LayerMask[2];
    private BoxCollider2D col; //CameraController needs to access this.
    public BoxCollider2D GetCollider_Camera() => col;
    const float skinWidth = 0.015f;

    [HideInInspector] public Vector2 inputValue; //This is used when calculating if this body goes through OneWay platform. Also, access level is public for CameraController.

    private float distBetweenRays = 0.5f;
    [SerializeField] private Vector2 minimumCollisionLength;
    private RaycastOrigins raycastOrigins;
    private int verticalRayCount;
    private int horizontalRayCount;
    private float verticalRaySpacing, horizontalRaySpacing;

    [SerializeField] private Vector2 moveAmount; //Just to show the actual moveAmount after all those calculation on the Inspector.

    [HideInInspector] public bool fallingThroughPlatform; //Public because the moving platform use this information in their MovePassenger().

    public CollisionInfo collisionInfo;

    [Header("Slope Management")]
    [SerializeField] private float maxSlopeAngle = 50f;
    public SlopeInfo slopeInfo;

    [Header("Interaction Management")]
    [SerializeField] LayerMask objectMask;
    public Weight weight = Weight.Average;
    public bool isPushalbe = true;
    public bool isFlying = false;
    private Dictionary<Transform, PhysicalObject> pushDictionary = new Dictionary<Transform, PhysicalObject>();
    private HashSet<Transform> movedObjects = new HashSet<Transform>();

    /// <summary>Prevents infinite recursion when push chains loop (e.g. A pushes B, B pushes A in the same resolution).</summary>
    private static readonly HashSet<PhysicalObject> s_MoveBodyInProgress = new HashSet<PhysicalObject>();

    public enum Weight{FeatherLight = 0, Light, Average, Heavy, DeadWeight}

    //--------------------------------------------------------------------------------------------------------------------------------------------------------
    private void Awake()
    {
        col = gameObject.GetComponent<BoxCollider2D>();
        collisionMaskArray[0] = collisionMask;
        collisionMaskArray[1] = objectMask;
    }
    private void Start()
    {
        CalculateRaySpacing();
    }
    public Vector2 GetMoveAmount()
    {
        return moveAmount;
    }


    //[Move]--------------------------------------------------------------------------------------------------------------------------------------------------------
    public void Move(Vector2 _moveAmount, bool _standingOnPlatform = false)
    {
        //#1 Since Vector2 parrameter can not have a default value, let's make some overload method. 
        //This method is called by moving platforms.
        moveAmount = MoveBody(_moveAmount, Vector2.zero, _standingOnPlatform);
    }

    public void Move(Vector2 _moveAmount, Vector2 _input)
    {
        //#2 This is the Mothed that will be called by unit itself. Mind that it is called every single frame.
        moveAmount = MoveBody(_moveAmount, _input);
    }

    public Vector2 MoveBody(Vector2 _moveAmount, Vector2 _input, bool _standingOnPlatform = false, bool _pushedByOther = false)
    {
        if (!s_MoveBodyInProgress.Add(this))
            return Vector2.zero;

        try
        {
        //#3 This is actual body movement. The reason it returns Vector2 value is to interact with other Physical Objects, like pushing each other.
        UpdateRayOrigins();
        movedObjects.Clear();

        collisionInfo.Reset();
        slopeInfo.Reset();
        slopeInfo.moveAmountOld = _moveAmount;

        inputValue = _input;

        if (_input.y == -1) fallingThroughPlatform = true;

        if (_moveAmount.y < 0)
        {
            SlideDownSlope(ref _moveAmount);
            if(!slopeInfo.slidingDownSlope) DescendSlope(ref _moveAmount);
        }

        if (_moveAmount.x != 0)
        {
            HorizontalCollision(ref _moveAmount);
        }

        if (_moveAmount.y != 0)
        {
            VerticalCollision(ref _moveAmount);

            if(slopeInfo.climbingSlope) ComplementClimbingSlope(ref _moveAmount);
        }

        if (_pushedByOther && !collisionInfo.below && !isFlying)
        {
            _moveAmount.y += skinWidth;
        }

        transform.Translate(_moveAmount);

        //# If this method is called by platform, in many cases, the VerticalCollision() will not detect if there's platform below. Thus this line is added.
        if(_standingOnPlatform)
        {
            collisionInfo.below = true;
        }

        return _moveAmount;
        }
        finally
        {
            s_MoveBodyInProgress.Remove(this);
        }
    }

    public Vector2 Push(float _moveAmount, bool _sHorizontal = true)
    {
        //This is the Method that will be called by other units who are trying to push this body.
        if (!isPushalbe) return Vector2.zero;

        switch(weight)
        {
            case Weight.FeatherLight: _moveAmount *= 0.8f; break;
            case Weight.Light: _moveAmount *= 0.7f; break;
            case Weight.Average: _moveAmount *= 0.6f; break;
            case Weight.Heavy: _moveAmount *= 0.5f; break;
            case Weight.DeadWeight: _moveAmount *= 0.4f; break;
        }


        //The -skinWidth in Y is to make sure that the pushed object check the vertical collision.
        //Without that, they might have trouble descending slope can collisionChecking.
        //But this also cause trouble that it can 'push -skinWidth' if the target is falling...
        if (_sHorizontal) { 
            Vector2 moveDistance = new Vector2(_moveAmount, isFlying ? 0 : -skinWidth);
            return MoveBody(moveDistance, Vector2.zero, false, true);
        }
        else {
            Vector2 moveDistance = new Vector2(0f, _moveAmount);
            return MoveBody(moveDistance, Vector2.zero, false, true);
        }
    }

    //[Collision Checking]--------------------------------------------------------------------------------------------------------------------------------------------------------
    private void HorizontalCollision(ref Vector2 _moveAmount)
    {
        //#1 Basic Settings
        float directionX = Mathf.Sign(_moveAmount.x);
        float rayLength;
        rayLength = (directionX == 1) ? _moveAmount.x + skinWidth : -_moveAmount.x + skinWidth;

        //#10 Let's add pushing functions here. (This is custom)

        for (int i = 0; i < horizontalRayCount; i++) {
            Vector2 rayOrigin = (directionX == -1) ? raycastOrigins.bottomLeft : raycastOrigins.bottomRight;
            rayOrigin += Vector2.up * (horizontalRaySpacing * i);
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.right * directionX, rayLength, collisionMaskArray[0] | collisionMaskArray[1]);
            Debug.DrawRay(rayOrigin, Vector2.right * directionX * rayLength * 15f, Color.red);
            if (hit) {
                //If the hit.layer is Object Mask, then : -----------------------------------------------------------------------------------------------------------------
                //This is PURELY CUSTOM so there can be many bugs.
                if(collisionMaskArray[1] == (collisionMaskArray[1] | (1 << hit.transform.gameObject.layer))){
                    if (!movedObjects.Contains(hit.transform)) {
                        movedObjects.Add(hit.transform);
                        PhysicalObject targetPhysicalObject = hit.transform?.GetComponent<PhysicalObject>();

                        //Prevent the  case that colliders without Physical Object component cause null reference error when they are to be pushed.
                        if (targetPhysicalObject != null) {
                            if (!pushDictionary.ContainsKey(hit.transform)) pushDictionary.Add(hit.transform, targetPhysicalObject);

                            float distanceToPushX = (directionX > 0) ? _moveAmount.x - (hit.distance - skinWidth) : _moveAmount.x + (hit.distance - skinWidth);
                            _moveAmount.x -= distanceToPushX;

                            float pushedDistance = pushDictionary[hit.transform].Push(distanceToPushX, true).x;

                            _moveAmount.x += pushedDistance;

                        }
                    }
                    else continue;
                }

                //If the hit.layer is CollisionMask, then: -----------------------------------------------------------------------------------------------------------------
                else { 
                //#6 Prevent the case that, the body can't move freely inside of moving and/or OneWay platforms.
                if (hit.distance == 0) {
                    continue;
                }

                //#2 The lowest horizontal ray will detect if there's slope to climb
                float slopeAngle = Vector2.Angle(hit.normal, Vector2.up);
                if (i == 0) ClimbSlope(ref _moveAmount, hit, slopeAngle, directionX);

                    //#3 Prevent other rays to interfere with slope climbing
                    if (!slopeInfo.climbingSlope || slopeAngle > maxSlopeAngle) {
                        //#4  Arrange moveAmount to blocked by side-walls
                        if (hit.distance != 0) _moveAmount.x = (hit.distance - skinWidth) * directionX;
                        else _moveAmount.x = 0;
                        rayLength = hit.distance;

                        //#5 Adjust moveAmountY in order to prevent the case that the body jitters when meeting wall or obstacles while climbing slopes.
                        if (slopeInfo.climbingSlope)
                        {
                            _moveAmount.y = Mathf.Tan(slopeInfo.slopeAngle * Mathf.Deg2Rad) * Mathf.Abs(_moveAmount.x);
                        }

                        collisionInfo.left = (directionX == -1);
                        collisionInfo.right = (directionX == 1);
                    }
                }
            }
        }
    }

    private void VerticalCollision(ref Vector2 _moveAmount) 
    {
        //#1 Basic Settings
        float directionY = Mathf.Sign(_moveAmount.y);
        float rayLength;
        rayLength = (directionY == 1) ? _moveAmount.y + skinWidth : -_moveAmount.y + skinWidth;

        //#1.5 Extend the downward ray at slope transitions so VerticalCollision can reach the ground.
        //     Case A (slope→flat): ClimbSlope displaced body upward last frame; ray must reach back down.
        //     Case B (flat→slope): ray origins shift by moveX into slope territory; ground is Tan(angle)*|moveX| lower.
        if (directionY == -1 && !slopeInfo.climbingSlope)
        {
            if (slopeInfo.slopeAngleOld > 0)
            {
                rayLength += Mathf.Sin(slopeInfo.slopeAngleOld * Mathf.Deg2Rad) * Mathf.Abs(_moveAmount.x);
            }
            else if (collisionInfo.belowOld)
            {
                rayLength += Mathf.Tan(maxSlopeAngle * Mathf.Deg2Rad) * Mathf.Abs(_moveAmount.x);
            }
        }

        for (int i = 0; i < verticalRayCount; i++) { 
            Vector2 rayOrigin = (directionY == -1) ? raycastOrigins.bottomLeft : raycastOrigins.topLeft;
            rayOrigin += Vector2.right * (verticalRaySpacing * i + _moveAmount.x);
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.up * directionY, rayLength, collisionMaskArray[0] | collisionMaskArray[1]);
            Debug.DrawRay(rayOrigin, Vector2.up * directionY * rayLength * 15f, Color.red);

            //#6 Collision check is only happens at the skin of the body. Automatically reset fallingThroughPlatform as soon as the checking area is out of platform. (This is custom)
            //The latter is to prevent if the Ray of (i == 0) hits nothing, the body can not goes through the OneWay platfrom since fallingThroughPlatform input is controlled by Move function once per frame.
            if(!hit && inputValue.y != -1) fallingThroughPlatform = false;

            if (hit) {
                //If the hit.layer is Object Mask, then : -----------------------------------------------------------------------------------------------------------------
                //This is PURELY CUSTOM so there can be many bugs.
                if (collisionMaskArray[1] == (collisionMaskArray[1] | (1 << hit.transform.gameObject.layer))) {
                    if (!movedObjects.Contains(hit.transform)) {
                        movedObjects.Add(hit.transform);
                        PhysicalObject targetPhysicalObject = hit.transform?.GetComponent<PhysicalObject>();

                        //Prevent the  case that colliders without Physical Object component cause null reference error when they are to be pushed.
                        //But when this case happens, Raycast hits the collider without Physical Obejct, so they can't check the original collision check. So you must avoid the situation.
                        if (targetPhysicalObject != null) {
                            if (!pushDictionary.ContainsKey(hit.transform))
                                pushDictionary.Add(hit.transform, targetPhysicalObject);

                            switch (pushDictionary[hit.transform].isFlying) {
                                //If the target is flying,they will be pushed vertically. However, if they are below us, we can standing on them.
                                case true:
                                    float distanceToPushY = (directionY > 0) ? _moveAmount.y - (hit.distance - skinWidth) : _moveAmount.y + (hit.distance - skinWidth);
                                    _moveAmount.y -= distanceToPushY;

                                    float pushedDistance = pushDictionary[hit.transform].Push(distanceToPushY, false).y;

                                    if (directionY < 0) collisionInfo.below = true;

                                    _moveAmount.y += pushedDistance;

                                    if (pushDictionary[hit.transform].collisionInfo.below) _moveAmount.y = 0f;
                                    break;

                                case false:
                                    break;
                            }
                        }
                    }
                    else continue;
                }
                //If the hit.layer is CollisionMask, then: -----------------------------------------------------------------------------------------------------------------
                else {
                    //#4 Ignore collisions if the platform above is OneWay thing.
                    if (hit.transform.gameObject.CompareTag("OneWayPlatform") || hit.transform.gameObject.CompareTag("DropThroughPlatform")) {
                        //#4.5 While player is jumping throguh OneWay platform, ignore collisions.
                        if (directionY == 1 || hit.distance == 0) continue;

                        //#4.5 If player is going down through OneWay platform, also ignore the collision.
                        if (fallingThroughPlatform && hit.transform.gameObject.CompareTag("DropThroughPlatform")) continue;
                    }

                    /*
                    //#4.5 Prevent the case that, if the moving platform goes throught the body(which means hit.distance is zero) stading on OneWay, body goes down without any input. (This is custom)
                    if (hit.distance == 0 && (inputValue.y == -1 || fallingThroughPlatform))
                    {
                        continue;
                    }
                    */

                    //#2  Arrange moveAmount to blocked by ground or ceilings.
                    if (hit.distance != 0) _moveAmount.y = (hit.distance - skinWidth) * directionY;
                    else _moveAmount.y = 0f;
                    rayLength = hit.distance;

                    //#3  Adjust moveAmountX in order to prevent the case that the body jitters when meeting ceilings while climbing slopes.
                    if (slopeInfo.climbingSlope)
                    {
                        _moveAmount.x = _moveAmount.y / Mathf.Tan(slopeInfo.slopeAngle * Mathf.Deg2Rad) * Mathf.Sign(_moveAmount.x);
                    }

                    // Keep grounded while climbing a slope; otherwise below can flicker false on uphill frames (directionY == 1).
                    collisionInfo.below = (directionY == -1) || slopeInfo.climbingSlope;
                    collisionInfo.above = (directionY == 1);
                    //#7 Prevent the case that, if there's other platform right below the OneWay Platform just body got through, the falling Info will not reset unitl the body gets through all of it.  (This is custom)
                    fallingThroughPlatform = false;

                    //#8 Prevent the case that, the unit can jump or perform their action while sliding down the slope.
                    if (slopeInfo.slidingDownSlope)
                    {
                        collisionInfo.below = false;
                    }
                }
            }
        }
    }
    //[Slope Handler]--------------------------------------------------------------------------------------------------------------------------------------------------------
    private void ClimbSlope(ref Vector2 _moveAmount, RaycastHit2D _hit, float _slopeAngle, float _directionX)
    {
        if (_slopeAngle > maxSlopeAngle) return;

        //#0 If the body climbs the slope RIGHT AFTER descended another slope, (which means, the body passes the V-shaped platform)
        //since the direction of climbing and desceding is correspond, the DescendSlope() will reduce the moveAmount even the body will NOT descend the previous slope but climb the next slope this frame.
        if (slopeInfo.descendingSlope)
        {
            //Thus, in that case, which means the ClimbSlope is called, rollback the DescendSlope()'s adjustment.
            slopeInfo.descendingSlope = false;
            _moveAmount = slopeInfo.moveAmountOld;
        }

        //#1 Adjust moveAmount to prevent the case that the body goes through the platform or flying when angle changes
        float distanceToSlopeStart = 0;
        if (_slopeAngle != slopeInfo.slopeAngleOld)
        {
            distanceToSlopeStart = _hit.distance - skinWidth;
            _moveAmount.x -= distanceToSlopeStart;
        }

        //#2 Basic Settings
        float moveDistance = (_moveAmount.x > 0) ? _moveAmount.x : -_moveAmount.x;
        float climbmoveAmountY = Mathf.Sin(_slopeAngle * Mathf.Deg2Rad) * moveDistance;

        //#3 Prevent interrupting jump
        if (_moveAmount.y <= climbmoveAmountY)
        {
            //#4 Arrange moveAmount to slide on the slope
            _moveAmount.y = climbmoveAmountY; //Mathf.Sin(slopeAngle * Mathf.Deg2Rad) * moveDistance;
            _moveAmount.x = Mathf.Cos(_slopeAngle * Mathf.Deg2Rad) * moveDistance * _directionX;

            collisionInfo.below = true;
            slopeInfo.climbingSlope = true;
            slopeInfo.slopeAngle = _slopeAngle;
            slopeInfo.slopeNormal = _hit.normal;
        }

        //#5 Restore subtracted value from #1
        _moveAmount.x += distanceToSlopeStart;
    }

    private void ComplementClimbingSlope(ref Vector2 _moveAmount)
    {
        //#1 Basic Settings
        float directionX = Mathf.Sign(_moveAmount.x);
        float rayLength = (directionX  == 1) ? _moveAmount.x + skinWidth : -_moveAmount.x + skinWidth;

        Vector2 rayOrigin = (directionX == -1) ? raycastOrigins.bottomLeft : raycastOrigins.bottomRight;
        rayOrigin += Vector2.up * _moveAmount.y;
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.right * directionX, rayLength, collisionMaskArray[0] | collisionMaskArray[1]);
        if(hit)
        {
            //#2 Adjust and Update velociyX and slopeAngle to prevent the case that the body stucks insided of the changepoint of two different slopes for a moment if the next one has higher angle.
            float slopeAngle = Vector2.Angle(hit.normal, Vector2.up);
            if(slopeAngle != slopeInfo.slopeAngle)
            {
                if(slopeAngle <= maxSlopeAngle)
                {
                    _moveAmount.x = (hit.distance - skinWidth) * directionX;
                    slopeInfo.slopeAngle = slopeAngle;
                    slopeInfo.slopeNormal = hit.normal;
                }
                else
                {
                    //#3 Prevent the case that the body jitters if the next slope is too steep to climb. !!!!!!!!CUSTOM BUX FIX!!!!!!!!!
                    _moveAmount = Vector2.zero;
                }
            }
        }
    }

    private void DescendSlope(ref Vector2 _moveAmount)
    {
        //#1 Basic Settings. Ray will be shot from the opposite boundary edge to direction of moving.
        //   No lateral movement → nothing to descend this frame; skip entirely to avoid spurious
        //   descendingSlope=true when standing still on a slope (moveX=0 collapses threshold to 0).
        if (_moveAmount.x == 0) return;

        float directionX = Mathf.Sign(_moveAmount.x);
        Vector2 rayOrigin = (directionX == -1) ? raycastOrigins.bottomRight : raycastOrigins.bottomLeft;
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, Mathf.Infinity, collisionMaskArray[0] | collisionMaskArray[1]);
        if(hit)
        {
            float slopeAngle = Vector2.Angle(hit.normal, Vector2.up);

            //#2 If the platform detected is a flat surface, or too steep to descend, return.
            if(slopeAngle == 0 || slopeAngle > maxSlopeAngle)
            {
                return;
            }

            //#3 Check the direction slope is facing. Return if the body would be climbing, not descending.
            if(Mathf.Sign(hit.normal.x) != directionX)
            {
                // Moving uphill: no descent adjustment, but confirm grounded via the leading (uphill) edge.
                // DescendSlope fires from the trailing edge which is far from the slope surface when climbing,
                // so ClimbSlope alone is insufficient near slope top edges where hit.distance can be 0.
                Vector2 leadingEdge = (directionX == -1) ? raycastOrigins.bottomLeft : raycastOrigins.bottomRight;
                RaycastHit2D leadingHit = Physics2D.Raycast(leadingEdge, Vector2.down, skinWidth * 3f, collisionMaskArray[0] | collisionMaskArray[1]);
                if (leadingHit)
                {
                    collisionInfo.below = true;
                    slopeInfo.slopeAngle = Vector2.Angle(leadingHit.normal, Vector2.up);
                    slopeInfo.slopeNormal = leadingHit.normal;
                }
                // #region agent log
                else { try { long _tsD=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); string _lpD=System.IO.Path.GetFullPath(UnityEngine.Application.dataPath+"/../debug-28cfb6.log"); System.IO.File.AppendAllText(_lpD,"{\"sessionId\":\"28cfb6\",\"hypothesisId\":\"DS-MISS\",\"location\":\"PhysicalObject:DescendSlope\",\"message\":\"DescendSlope:LeadingHitMiss\",\"data\":{\"leadingEdgeX\":"+leadingEdge.x+",\"leadingEdgeY\":"+leadingEdge.y+",\"moveAmountX\":"+_moveAmount.x+",\"directionX\":"+directionX+",\"trailingHitDist\":"+hit.distance+",\"belowBeforeFix\":"+collisionInfo.below.ToString().ToLower()+"},\"timestamp\":"+_tsD+"}\n"); } catch {} }
                // #endregion
                return;
            }

            //#4 Verify the body is actually on the slope. A skinWidth tolerance is added so that minor
            //   floating-point drift or a one-frame lift-off does not falsely abort descent.
            if (hit.distance - skinWidth > Mathf.Tan(slopeAngle * Mathf.Deg2Rad) * Mathf.Abs(_moveAmount.x) + skinWidth)
            {
                return;
            }

            float moveDistance = (_moveAmount.x > 0) ? _moveAmount.x : -_moveAmount.x;
            float descendmoveAmountY = Mathf.Sin(slopeAngle * Mathf.Deg2Rad) * moveDistance;

            //#4 Arrange moveAmount to slide down the slope
            _moveAmount.x = Mathf.Cos(slopeAngle * Mathf.Deg2Rad) * moveDistance * directionX;
            _moveAmount.y -= descendmoveAmountY;

            collisionInfo.below = true;
            slopeInfo.descendingSlope = true;
            slopeInfo.slopeAngle = slopeAngle;
            slopeInfo.slopeNormal = hit.normal;
        }
    }

    private void SlideDownSlope(ref Vector2 _moveAmount)
    {
        for(int i = 0;  i < 2; i++)
        {
            float rayLength = (_moveAmount.y >= 0) ? _moveAmount.y + skinWidth: -_moveAmount.y + skinWidth;
            Vector2 rayOrigin = (i == 0) ? raycastOrigins.bottomLeft : raycastOrigins.bottomRight;

            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayLength, collisionMaskArray[0] | collisionMaskArray[1]);
            if (hit)
            {
                float slopeAngle = Vector2.Angle(hit.normal, Vector2.up);
                if (slopeAngle > maxSlopeAngle)
                {
                    //#2 Calculate moveAmountX.
                    _moveAmount.x = (Mathf.Abs(_moveAmount.y) - hit.distance) / Mathf.Tan(slopeAngle * Mathf.Deg2Rad);

                    //#3 Apply sliding direction.
                    _moveAmount.x *= (hit.normal.x > 0) ? 1 : -1;

                    slopeInfo.slopeAngle = slopeAngle;
                    slopeInfo.slidingDownSlope = true;
                    slopeInfo.slopeNormal = hit.normal;
                }
            }
        }

    }
    
    //[Raycast Functions]----------------------------------------------------------------------------------------------------------------------------------------------------------
    private void UpdateRayOrigins()
    {
        Bounds bounds = col.bounds;
        bounds.Expand(skinWidth * -2);

        raycastOrigins.bottomLeft = new Vector2(bounds.min.x, bounds.min.y);
        raycastOrigins.bottomRight = new Vector2(bounds.max.x, bounds.min.y);
        raycastOrigins.topLeft = new Vector2(bounds.min.x, bounds.max.y);
        raycastOrigins.topRight = new Vector2(bounds.max.x, bounds.max.y);
    }
    private void CalculateRaySpacing()
    {
        Bounds bounds = col.bounds;
        bounds.Expand(skinWidth * -2);

        float boundsWidth = bounds.size.x;
        float boundsHeight = bounds.size.y;

        horizontalRayCount = Mathf.RoundToInt(boundsHeight / distBetweenRays);
        verticalRayCount = Mathf.RoundToInt(boundsWidth / distBetweenRays);

        //Slove the problem of, if the collider's size is less then 1, RayCount becoms 1.
        //'26.04.15
        horizontalRayCount = Mathf.Max(2, horizontalRayCount);
        verticalRayCount = Mathf.Max(2, verticalRayCount);

        horizontalRaySpacing = bounds.size.y / (horizontalRayCount - 1);
        verticalRaySpacing = bounds.size.x / (verticalRayCount - 1);
        minimumCollisionLength.x = horizontalRaySpacing;
        minimumCollisionLength.y = verticalRaySpacing;
    }

    public void UB_ReCalculateRaySpacing()
    {
        CalculateRaySpacing();
    }
    //----------------------------------------------------------------------------------------------------------------------------------------------------------


    private struct RaycastOrigins
    {
        public Vector2 topLeft, topRight;
        public Vector2 bottomLeft, bottomRight;
    }

    [System.Serializable]
    public struct CollisionInfo
    {
        public bool above, below;
        public bool right, left;
        /// <summary>Whether the body was grounded in the previous frame.</summary>
        [HideInInspector] public bool belowOld;

        public void Reset()
        {
            belowOld = below;
            above = below = false;
            right = left = false;
        }
    }

    [System.Serializable]
    public struct SlopeInfo
    {
        public float slopeAngle;
        public bool climbingSlope;
        public bool descendingSlope;
        public bool slidingDownSlope;
        [HideInInspector] public float slopeAngleOld; //Only used by ClimbingSlope - #1
        [HideInInspector] public Vector2 moveAmountOld;  //Only used by ClimbingSlope = #0
        [HideInInspector] public Vector2 slopeNormal;

        public void Reset()
        {
            climbingSlope = descendingSlope = false;

            slopeAngleOld = slopeAngle;
            slidingDownSlope = false;
            slopeAngle = 0;
            slopeNormal = Vector2.zero;
        } 
    }
}
