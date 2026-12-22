using UnityEngine;
public static class FariwalkCamera {
    static Camera target;
    static Transform root;
    static Vector3 endPosition, moveDelta, savedCamera, appliedOffset;
    static float tickTime;
    static bool validSample, applied, hooked;
    public static CollisionFlags Move(CharacterController controller, Vector3 movement, Camera camera) {
        Restore();
        var player = controller.transform;
        var before = player.position;
        var flags = controller.Move(movement);
        var after = player.position;
        target = camera;
        root = player;
        endPosition = after;
        tickTime = Time.fixedTime;
        var observed = after - before;
        moveDelta = new Vector3(observed.x, 0f, observed.z);
        validSample = moveDelta.sqrMagnitude > 0.00000001f && observed.sqrMagnitude <= 0.1225f;
        if (!hooked && camera != null) {
            Camera.onPreCull += BeforeRender;
            Camera.onPostRender += AfterRender;
            hooked = true;
        }
        return flags;
    }
    public static float OffsetFraction(float now, float tick, float step) {
        if (step <= 0f || now < tick - 0.0005f || now >= tick + step) return 0f;
        return 1f - Mathf.Clamp01((now - tick) / step);
    }
    static void BeforeRender(Camera camera) {
        if (camera != target || camera == null) return;
        Restore();
        if (!validSample || root == null) return;
        var cameraTransform = camera.transform;
        if (cameraTransform == root || !cameraTransform.IsChildOf(root)) return;
        if ((root.position - endPosition).sqrMagnitude > 0.000001f) return;
        float fraction = OffsetFraction(Time.time, tickTime, Time.fixedDeltaTime);
        if (fraction <= 0f) return;
        appliedOffset = moveDelta * -fraction;
        savedCamera = cameraTransform.position;
        cameraTransform.position = savedCamera + appliedOffset;
        applied = true;
    }
    static void AfterRender(Camera camera) {
        if (camera == target) Restore();
    }
    static void Restore() {
        if (!applied) return;
        applied = false;
        if (target != null) {
            var tr = target.transform;
            // Keep a deliberate adjustment by other render callbacks, if any.
            var changed = tr.position - (savedCamera + appliedOffset);
            tr.position = changed.sqrMagnitude < 0.00000001f ? savedCamera : tr.position - appliedOffset;
        }
    }
}