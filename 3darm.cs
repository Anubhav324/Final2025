using UnityEngine;

[ExecuteInEditMode]
public class RefinedCCDIK : MonoBehaviour
{
    public enum Axis { X = 0, Y = 1, Z = 2 }

    [System.Serializable]
    public class JointData
    {
        public Transform joint;           // pivot transform for this joint
        public Axis primaryAxis = Axis.X; // local axis used for clamping
        public bool clamp = false;
        public float min = -180f;
        public float max = 180f;
        public bool lockOtherAxes = true; // if true, only the primary axis changes (others preserved)
    }

    [Header("Chain (root -> ... -> end)")]
    public JointData[] joints;           // ordered root..endEffector (last is end effector pivot)
    public Transform target;             // world-space target
    public Transform pole = null;        // optional pole to stabilize plane

    [Header("Solver")]
    [Range(1, 50)] public int maxIterations = 12;
    public float tolerance = 0.01f;      // meters
    [Range(0f, 1f)] public float rotationWeight = 1f;  // how strongly each computed delta applies (0..1)
    public bool baseYOnly = false;       // if true, first joint only rotates around Y

    [Header("Smoothing")]
    public bool smooth = true;
    public float smoothSpeed = 10f;      // higher = faster interpolation

    [Header("End effector")]
    public Vector3 endEffectorLocalOffset = Vector3.zero;

    [Header("Debug")]
    public bool drawGizmos = true;
    public Color chainColor = Color.cyan;
    public float gizmoSphereSize = 0.02f;

    // internal
    Quaternion[] targetLocalRotations;
    Quaternion[] startLocalRotations;

    void Start()
    {
        Initialize();
        Debug.Log("Refinedccdik start");
    }

    void OnValidate()
    {
        // ensure arrays exist in editor
        if (joints == null) return;
        if (targetLocalRotations == null || targetLocalRotations.Length != joints.Length)
            Initialize();
    }

    void Initialize()
    {
        if (joints == null || joints.Length == 0) return;
        targetLocalRotations = new Quaternion[joints.Length];
        startLocalRotations = new Quaternion[joints.Length];
        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i].joint != null)
            {
                startLocalRotations[i] = joints[i].joint.localRotation;
                targetLocalRotations[i] = joints[i].joint.localRotation;
            }
            else
            {
                startLocalRotations[i] = Quaternion.identity;
                targetLocalRotations[i] = Quaternion.identity;
            }
        }
    }

    void LateUpdate()
    {
        Debug.Log("Refinedccdik Lateupdate");
        if (joints == null || joints.Length < 2 || target == null) return;

        // initial end effector world pos
        Transform endT = joints[joints.Length - 1].joint;
        Vector3 endPos = endT.TransformPoint(endEffectorLocalOffset);

        // quick check
        if ((target.position - endPos).sqrMagnitude <= tolerance * tolerance) return;

        // Run CCD
        for (int iter = 0; iter < maxIterations; iter++)
        {
            for (int i = joints.Length - 2; i >= 0; i--)
            {
                Transform joint = joints[i].joint;
                if (joint == null) continue;

                // recompute end pos (could be updated by previous joints)
                endPos = endT.TransformPoint(endEffectorLocalOffset);

                // vec from joint to end and joint to target
                Vector3 toEnd = endPos - joint.position;
                Vector3 toTarget = target.position - joint.position;

                if (toEnd.sqrMagnitude < Mathf.Epsilon || toTarget.sqrMagnitude < Mathf.Epsilon) continue;

                // apply pole projection if provided to stabilize the plane
                if (pole != null)
                {
                    Vector3 planeNormal = (pole.position - joint.position).normalized;
                    toEnd = Vector3.ProjectOnPlane(toEnd, planeNormal);
                    toTarget = Vector3.ProjectOnPlane(toTarget, planeNormal);
                    if (toEnd.sqrMagnitude < Mathf.Epsilon || toTarget.sqrMagnitude < Mathf.Epsilon) continue;
                }

                // compute minimal rotation from toEnd to toTarget (world space)
                Quaternion fromTo = Quaternion.FromToRotation(toEnd.normalized, toTarget.normalized);

                // blend rotation by weight
                Quaternion deltaRot = Quaternion.Slerp(Quaternion.identity, fromTo, Mathf.Clamp01(rotationWeight));

                // apply rotation around joint (world space)
                joint.rotation = deltaRot * joint.rotation;

                // Now optional: clamp local rotation on primary axis
                if (joints[i].clamp)
                {
                    Vector3 e = joint.localEulerAngles;
                    e = NormalizeAngles(e);
                    int axisIndex = (int)joints[i].primaryAxis;
                    float clamped = Mathf.Clamp(e[axisIndex], joints[i].min, joints[i].max);
                    if (joints[i].lockOtherAxes)
                    {
                        Vector3 eNew = e;
                        eNew[axisIndex] = clamped;
                        joint.localEulerAngles = eNew;
                    }
                    else
                    {
                        // If not locking other axes, only set the primary axis value and preserve others
                        Vector3 current = joint.localEulerAngles;
                        current = NormalizeAngles(current);
                        current[axisIndex] = clamped;
                        joint.localEulerAngles = current;
                    }
                }

                // Special-case: if this is the base (i==0) and baseYOnly, preserve X/Z local rotation
                if (i == 0 && baseYOnly)
                {
                    Vector3 e = joint.localEulerAngles;
                    e = NormalizeAngles(e);
                    float y = e.y;
                    joint.localEulerAngles = new Vector3(0f, y, 0f);
                }

                // update end position for next joint iteration
                endPos = endT.TransformPoint(endEffectorLocalOffset);

                // check tolerance
                if ((target.position - endPos).sqrMagnitude <= tolerance * tolerance) break;
            }

            // check outer loop break condition
            endPos = endT.TransformPoint(endEffectorLocalOffset);
            if ((target.position - endPos).sqrMagnitude <= tolerance * tolerance) break;
        }

        // store targets and smooth toward them (we read current local rotations as targets)
        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i].joint == null) continue;
            targetLocalRotations[i] = joints[i].joint.localRotation;
        }

        if (smooth)
        {
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i].joint == null) continue;
                joints[i].joint.localRotation = Quaternion.Slerp(startLocalRotations[i], targetLocalRotations[i], 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
                startLocalRotations[i] = joints[i].joint.localRotation; // update start for next frame
            }
        }
        else
        {
            // no smoothing: just keep current as start for next time
            for (int i = 0; i < joints.Length; i++)
                if (joints[i].joint != null) startLocalRotations[i] = joints[i].joint.localRotation;
        }
    }

    // Normalize euler angles to [-180,180]
    Vector3 NormalizeAngles(Vector3 a)
    {
        a.x = (a.x + 180f) % 360f - 180f;
        a.y = (a.y + 180f) % 360f - 180f;
        a.z = (a.z + 180f) % 360f - 180f;
        return a;
    }

    void OnDrawGizmos()
    {
        if (!drawGizmos || joints == null || joints.Length == 0) return;
        Gizmos.color = chainColor;
        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i].joint == null) continue;
            Gizmos.DrawSphere(joints[i].joint.position, gizmoSphereSize);
            if (i < joints.Length - 1 && joints[i + 1].joint != null)
                Gizmos.DrawLine(joints[i].joint.position, joints[i + 1].joint.position);
        }

        // draw end effector to target line
        if (target != null && joints[joints.Length - 1].joint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(joints[joints.Length - 1].joint.TransformPoint(endEffectorLocalOffset), target.position);
        }

        // pole
        if (pole != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawSphere(pole.position, gizmoSphereSize * 1.2f);
        }
    }
}