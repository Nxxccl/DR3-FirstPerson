#pragma once
#include <cmath>
#include <algorithm>
#include "Camera.h"
#include "Eye.h"
namespace optics {
using V = dr3fp::Vec3;
inline V xyz(dr3eye::Vec3 a) { return {a.x, a.y, a.z}; }
inline V add(V a, V b) { return {a.x + b.x, a.y + b.y, a.z + b.z}; }
inline V sub(V a, V b) { return {a.x - b.x, a.y - b.y, a.z - b.z}; }
inline V scale(V a, float k) { return {a.x * k, a.y * k, a.z * k}; }
inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
inline float sq(V a) { return dot(a, a); }
inline V normal(V a) {
    float l = sq(a);
    return l < 1.e-7f ? V{} : scale(a, 1.f / std::sqrt(l));
}
inline V cross(V a, V b) { return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x}; }
struct Lens {
    V origin, front, up;
    float degrees, nearPlane;
};
struct Config {
    float forward = .115f, height = 0.f, side = 0.f, nearPlane = .15f, fov = 69.f, aimFov = 55.f,
          aimRange = 15.f;
    // Leave both edges of the shield/axe pose visible. The largest measured
    // helmet and mask extent from the head pivot is 0.2153 m on these outfits.
    float shieldRight = .041f, shieldRise = .082f, shieldForward = .025f, headMargin = .222f;
};
inline bool hasShield(uint32_t key) {
    // Military Shield & Axe, Riot Shield & Baton, and their shield components.
    return key == 474938438u || key == 1331108449u || key == 412568923u || key == 673692940u;
}
struct Camera {
    uint64_t lastActor = 0;
    double previous = 0;
    float vertical = 0, zoom = 0;
    V offset{};
    float shield = 0, clearance = 0;
    uint64_t fallen = 0;
    double uprightSince = 0;
    void down(uint64_t id) {
        fallen = id;
        uprightSince = 0;
        reset();
    }
    void reset() {
        previous = 0;
        lastActor = 0;
    }
    bool calculate(const dr3fp::Frame &f, const dr3eye::Sample &player, double now, const Config &c,
                   Lens &lens) {
        if (f.status || f.input != 1 || (f.mode != 2 && f.mode != 3) || player.flags ||
            player.actor != f.actor || !player.id)
            return false;
        V root = xyz(player.root), native = normal(f.forward);
        if (sq(sub(root, f.root)) > .5f || sq(sub(f.position, root)) > 56.25f ||
            !dr3fp::detail::unit(native))
            return false;
        const bool aim = f.mode == 3;
        // Keep the native mouse direction. Filter only the local head offset, never
        // the player's motion, so running and turning do not lag behind the controls.
        V eye = player.tracked ? sub(xyz(player.eyes), root) : V{0, 1.68f, 0};
        if (!player.tracked && f.headValid) {
            V h = sub(f.head, root);
            eye = {h.x, h.y + .078f, h.z};
        }
        // Some blast animations lower the head before the ragdoll flag changes.
        // Stay out of first person through the entire recovery, including the
        // single-frame upright poses during a roll.
        const float lean2 = eye.x * eye.x + eye.z * eye.z;
        if (!(eye.y >= 1.18f && eye.y < 2.38f && lean2 < .61f * .61f)) {
            down(player.id);
            return false;
        }
        if (fallen == player.id) {
            if (eye.y < 1.38f || lean2 > .5f * .5f) {
                uprightSince = 0;
                return false;
            }
            if (!uprightSince)
                uprightSince = now;
            if (now - uprightSince < .14)
                return false;
        }
        fallen = 0;
        uprightSince = 0;
        const float dt = float(now - previous);
        const bool cut = lastActor != player.id || previous <= 0 || dt < 0 || dt > .24f;
        previous = now;
        lastActor = player.id;
        float relax = cut ? 1.f : 1.f - std::exp(-dt * 18.f);
        float blend = cut ? 1.f : 1.f - std::exp(-dt * 23.f);
        zoom += (float(aim) - zoom) * blend;
        shield += (float(hasShield(player.equipped)) - shield) * blend;
        if (shield < .0002f)
            shield = 0.f;
        const float crouch = std::clamp((1.48f - eye.y) * 4.0f, 0.f, 1.f);
        const float desired = 1.675f + (eye.y - 1.675f) * (.24f + .76f * crouch);
        vertical += (desired - vertical) * relax;
        V local = {eye.x, 0, eye.z};
        float length = std::sqrt(sq(local));
        if (length > .30f)
            local = scale(local, .30f / length);
        offset = add(offset, scale(sub(local, offset), relax));
        // Follow a little lean, but never attach the camera to an animated helmet.
        V side = normal(cross(f.up, native));
        if (sq(side) < .95f)
            return false;
        V planar = normal({native.x, 0.f, native.z});
        V origin = add(root, {0, vertical + c.height, 0});
        origin = add(origin, scale(offset, .34f + zoom * .21f));
        origin = add(origin, scale(planar, c.forward + std::max(0.f, -native.y) * .085f));
        origin = add(origin, scale(side, c.side));
        // DR3 uses a right-handed view. The left arm carries the shield. Bias the
        // eye toward the weapon side, without moving either hand or the hitbox.
        if (shield > 0) {
            origin.y += shield * c.shieldRise;
            origin = add(origin, scale(side, -shield * c.shieldRight));
            origin = add(origin, scale(planar, shield * c.shieldForward));
        }
        // A sprint can carry the head considerably farther than the filtered
        // offset. Enforce clearance in the view direction without copying head bob.
        const V head = player.tracked ? xyz(player.head) : f.head;
        const bool locate = (player.tracked || f.headValid) && sq(sub(head, root)) > .16f;
        const float inFront = locate ? dot(sub(head, origin), native) : -.3f;
        const float need = locate ? std::clamp(inFront + c.headMargin - c.nearPlane, 0.f, .40f) : 0.f;
        const float decay = cut ? 0.f : std::exp(-dt * 8.f);
        clearance = std::max(need, clearance * decay);
        if (clearance < .0002f)
            clearance = 0.f;
        // Split the correction between the eye and the near plane. Move along
        // the actual sight line: a horizontal shift fails when looking downstairs.
        const float shift = std::max(std::min(.120f, .56f * clearance), clearance - .130f);
        origin = add(origin, scale(native, shift));
        V front = native;
        if (zoom > 0.f && c.aimRange > 0.f) {
            V center = add(f.position, scale(native, c.aimRange));
            V converge = normal(sub(center, origin));
            if (dot(converge, native) > .98f)
                front = normal(add(native, scale(sub(converge, native), zoom)));
        }
        V up = normal(sub(f.up, scale(front, dot(f.up, front))));
        if (!dr3fp::detail::unit(up) || !dr3fp::detail::sane(origin))
            return false;
        // Use the current (not smoothed) pose for the last few centimeters.
        float nearClip = c.nearPlane;
        if (locate) {
            float headEnd = dot(sub(head, origin), front) + c.headMargin;
            nearClip = std::clamp(headEnd, c.nearPlane, .29f);
        }
        lens = {origin, front, up, c.fov + zoom * (c.aimFov - c.fov), nearClip};
        return true;
    }
};
} // namespace optics
