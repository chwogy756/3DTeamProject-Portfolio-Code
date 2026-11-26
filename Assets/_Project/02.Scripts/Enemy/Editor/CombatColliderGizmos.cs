using UnityEditor;
using UnityEngine;

/// <summary>
/// 플레이 중 트롤 접촉 박스와 플레이어 피격 캡슐을 표시하는 에디터 디버그 도구
/// </summary>
static class CombatColliderGizmos
{
    const int ArcSegments = 24;

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    static void DrawTrollContact(EnemyModel model, GizmoType gizmoType)
    {
        if (!Application.isPlaying || !model.isActiveAndEnabled ||
            !(model.ContactCollider is BoxCollider box) || !box.enabled)
            return;

        Enemy enemy = model.GetComponentInParent<Enemy>();
        if (enemy == null || enemy.Definition == null)
            return;

        string enemyId = enemy.Definition.EnemyId;
        if (enemyId != "Troll_Boss" && enemyId != "Troll_MidBoss")
            return;

        EnemyAttack attack = enemy.GetComponentInChildren<EnemyAttack>();
        bool playerOverlap = attack != null && attack.HasPlayerChargeOverlapThisFrame;

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = box.transform.localToWorldMatrix;
        Gizmos.color = playerOverlap ? Color.red : Color.yellow;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.color = previousColor;
        Gizmos.matrix = previousMatrix;
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    static void DrawPlayerHurtbox(CombatTarget target, GizmoType gizmoType)
    {
        if (!Application.isPlaying || !target.isActiveAndEnabled || target.Team != CombatTeam.Player ||
            !target.TryGetComponent(out CapsuleCollider capsule) || !capsule.enabled)
            return;

        Transform capsuleTransform = capsule.transform;
        int axis = capsule.direction;
        Vector3 scale = capsuleTransform.lossyScale;
        float radius = capsule.radius * Mathf.Max(Mathf.Abs(scale[(axis + 1) % 3]),
            Mathf.Abs(scale[(axis + 2) % 3]));
        float halfSegment = Mathf.Max(0f, capsule.height * Mathf.Abs(scale[axis]) * 0.5f - radius);

        Vector3 localAxis = Vector3.zero;
        localAxis[axis] = 1f;
        Quaternion rotation = capsuleTransform.rotation * Quaternion.FromToRotation(Vector3.up, localAxis);

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = Matrix4x4.TRS(capsuleTransform.TransformPoint(capsule.center), rotation, Vector3.one);
        Gizmos.color = Color.cyan;

        Vector3 top = Vector3.up * halfSegment;
        Vector3 bottom = -top;
        DrawCapsuleProfile(top, bottom, Vector3.right, radius);
        DrawCapsuleProfile(top, bottom, Vector3.forward, radius);
        DrawArc(top, Vector3.right, Vector3.forward, radius, Mathf.PI * 2f);
        DrawArc(bottom, Vector3.right, Vector3.forward, radius, Mathf.PI * 2f);

        Gizmos.color = previousColor;
        Gizmos.matrix = previousMatrix;
    }

    static void DrawCapsuleProfile(Vector3 top, Vector3 bottom, Vector3 sideways, float radius)
    {
        Vector3 side = sideways * radius;
        Gizmos.DrawLine(top + side, bottom + side);
        Gizmos.DrawLine(top - side, bottom - side);
        DrawArc(top, sideways, Vector3.up, radius, Mathf.PI);
        DrawArc(bottom, sideways, Vector3.down, radius, Mathf.PI);
    }

    static void DrawArc(Vector3 center, Vector3 firstAxis, Vector3 secondAxis, float radius, float radians)
    {
        Vector3 previous = center + firstAxis * radius;
        for (int segment = 1; segment <= ArcSegments; segment++)
        {
            float angle = radians * segment / ArcSegments;
            Vector3 point = center +
                (firstAxis * Mathf.Cos(angle) + secondAxis * Mathf.Sin(angle)) * radius;

            Gizmos.DrawLine(previous, point);
            previous = point;
        }
    }
}
