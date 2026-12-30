#pragma once
// Read-only DR3 1.0.0.6 player pose sampler for the local single-player build.
// Call on the game thread. No engine calls, allocation, writes or saved pointers.
#include <windows.h>
#include <stdint.h>
#include <math.h>

namespace dr3eye {
using Addr = uintptr_t;
struct Vec3 {
    float x, y, z;
};
enum Flags : unsigned {
    Cinematic = 1,
    Vehicle = 2,
    Grappled = 4,
    Ragdoll = 8,
    Rolling = 16,
    Inactive = 32
};
struct Sample {
    Addr actor;
    uint64_t id;
    uint32_t equipped;
    Vec3 root, forward, eyes, head, neck;
    unsigned flags;
    bool tracked;
    int poseMode, bones;
    uint32_t animation[8];
};
namespace detail {
template <class T> inline T at(Addr p) { return *reinterpret_cast<const volatile T *>(p); }
inline Addr ptr(Addr p) { return at<Addr>(p); }
inline bool valid(Addr p) { return p >= 0x10000 && p < 0x7fffffff0000ULL; }
inline int integer(Addr p) { return at<int>(p); }
inline Vec3 vec(Addr p) { return {at<float>(p), at<float>(p + 4), at<float>(p + 8)}; }
inline Vec3 add(Vec3 a, Vec3 b) { return {a.x + b.x, a.y + b.y, a.z + b.z}; }
inline Vec3 sub(Vec3 a, Vec3 b) { return {a.x - b.x, a.y - b.y, a.z - b.z}; }
inline Vec3 mul(Vec3 a, float k) { return {a.x * k, a.y * k, a.z * k}; }
inline float sq(Vec3 a) { return a.x * a.x + a.y * a.y + a.z * a.z; }
inline bool distance(Vec3 a, Vec3 b, float low, float high) {
    const float d = sq(sub(a, b));
    return d >= low * low && d <= high * high;
}
constexpr uint32_t tag(const char *text) {
    uint32_t value = 0;
    while (*text)
        value = value * 65599u + static_cast<unsigned char>(*text++);
    return value;
}
// These are DR3's registered component handles. Empty slots can share
// the engine's null handle. A live component must still own this actor.
inline Addr body(Addr handle, Addr actor) {
    if (!valid(handle) || integer(handle + 16) <= 0)
        return 0;
    const Addr b = ptr(handle + 8);
    return valid(b) && ptr(b + 8) == actor ? b : 0;
}
inline Addr component(Addr actor, uint32_t key) {
    Addr e = ptr(actor + 0x18);
    for (unsigned i = 0; i < 192 && valid(e); ++i, e = ptr(e + 16)) {
        if (at<uint32_t>(e) != key)
            continue;
        const Addr b = body(ptr(e + 8), actor);
        if (b)
            return b;
    }
    return 0;
}
// Read only the selected native slot. A shield in another slot, on the
// pavement or in a follower's hand must never affect the camera.
inline uint32_t selected(Addr root, Addr actor, uint64_t actorId) {
    __try {
        const Addr bag = component(actor, tag("cInventoryComponent"));
        if (!valid(bag))
            return 0;
        const int n = integer(bag + 0xe0), capacity = integer(bag + 0xe8), slot = integer(bag + 0xec);
        constexpr int maxSlots = (0xe0 - 0x20) / 16;
        if (n < 1 || n > capacity || capacity > maxSlots || slot < 0 || slot >= n)
            return 0;
        const Addr cell = bag + 0x20 + 16 * slot;
        const uint64_t id = at<uint64_t>(cell);
        const unsigned index = unsigned(id >> 48);
        const Addr manager = ptr(root + 0x10);
        if (!valid(manager) || index == 0xffff)
            return 0;
        const Addr pool = ptr(manager + 0x80);
        if (!valid(pool))
            return 0;
        const unsigned length = at<unsigned>(pool + 0x10);
        const Addr first = ptr(pool);
        if (!valid(first) || index >= length || length > 65536)
            return 0;
        const Addr object = first + index * 0xb8;
        if (ptr(object + 16) != id)
            return 0;
        const Addr def = ptr(object);
        if (!valid(def))
            return 0;
        const uint32_t key = at<uint32_t>(def + 0x2c);
        const Addr owner = component(object, tag("cInventoriedComponent"));
        if (!valid(owner) || ((ptr(owner + 0x10) ^ actorId) & 0x0000ffffffffffffULL))
            return 0;
        return ptr(object + 16) == id && ptr(object) == def && ptr(cell) == id &&
                       integer(bag + 0xec) == slot && ptr(bag + 8) == actor && ptr(actor + 16) == actorId
                   ? key
                   : 0;
    } __except (EXCEPTION_EXECUTE_HANDLER) {
        return 0;
    }
}
struct Matrix {
    float v[3][4];
};
inline Matrix matrix(Addr p) {
    Matrix a{};
    for (int i = 0; i < 3; ++i)
        for (int j = 0; j < 4; ++j)
            a.v[i][j] = at<float>(p + 16 * i + 4 * j);
    return a;
}
inline Vec3 translation(const Matrix &m) { return {m.v[0][3], m.v[1][3], m.v[2][3]}; }
inline Matrix compose(const Matrix &a, const Matrix &b) {
    Matrix m{};
    for (int i = 0; i < 3; ++i) {
        for (int j = 0; j < 4; ++j)
            m.v[i][j] = a.v[i][0] * b.v[0][j] + a.v[i][1] * b.v[1][j] + a.v[i][2] * b.v[2][j];
        m.v[i][3] += a.v[i][3];
    }
    return m;
}
inline Matrix rotation(Vec3 q, float w, Vec3 pos) {
    const float x = q.x, y = q.y, z = q.z;
    return {{{1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), pos.x},
             {2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), pos.y},
             {2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y), pos.z}}};
}
// gameActor+0x34 is the rotation axis, +0x40 the angle in radians.
// This duplicates the read-only result of 579680 -> 579610 -> 10C30.
inline bool world(Addr base, Addr g, Addr t, Sample &s, Matrix &root) {
    const Addr spatial = ptr(t + 0x20);
    if (!valid(spatial))
        return false;
    s.root = vec(spatial + 4);
    if (!(sq(s.root) < 1.e10f))
        return false;
    if (valid(g) && ptr(g) == base + 0x136a650) {
        const Vec3 axis = vec(g - 0x34);
        const float angle = at<float>(g - 0x28), length = sq(axis);
        if (!(length >= 0 && length < 1.e8f && fabsf(angle) < 1.e5f))
            return false;
        const Vec3 unit = length > 1.e-12f ? mul(axis, 1.f / sqrtf(length)) : Vec3{1, 0, 0};
        root = rotation(mul(unit, sinf(angle * .5f)), cosf(angle * .5f), s.root);
    } else {
        const Vec3 q = vec(t + 0x10);
        const float w = at<float>(t + 0x1c), n = sq(q) + w * w;
        if (!(n > .7f && n < 1.3f))
            return false;
        const float inv = 1.f / sqrtf(n);
        root = rotation(mul(q, inv), w * inv, s.root);
    }
    s.forward = {root.v[0][2], root.v[1][2], root.v[2][2]};
    Vec3 f = {s.forward.x, 0, s.forward.z};
    f = sq(f) > .001f ? mul(f, 1.f / sqrtf(sq(f))) : Vec3{0, 0, 1};
    // Male bind pose. Never use this as a sampled animated pose.
    s.eyes = add(add(s.root, Vec3{0, 1.6794f, 0}), mul(f, .07175f));
    s.head = add(add(s.root, Vec3{0, 1.6294f, 0}), mul(f, -.0199f));
    s.neck = add(add(s.root, Vec3{0, 1.5248f, 0}), mul(f, -.0199f));
    return true;
}
// 9AABC0, 8324A0 and 19E878: a 3x4 matrix array, either in world space
// or relative to each parent. 846DD0 uses 36-byte skeleton entries.
inline bool pose(Addr base, Addr g, Sample &s, const Matrix &root) {
    if (!valid(g) || ptr(g) != base + 0x136a650)
        return false;
    const Addr p = ptr(g + 0x10);
    if (!valid(p))
        return false;
    s.poseMode = integer(p + 0xb4);
    s.bones = integer(p + 0x1c);
    if ((unsigned)s.poseMode > 1 || s.bones < 121 || s.bones > 256)
        return false;
    const Addr skel = ptr(p + 0x10), data = ptr(p + 0x20);
    if (!valid(skel) || !valid(data) || !ptr(p + 0x28))
        return false;
    const Addr storage = ptr(skel + 0x48), off = ptr(skel + 0x50);
    if (!valid(storage) || !ptr(storage + 8) || off > 0x40000000)
        return false;
    const Addr h = ptr(storage) + off;
    if (!valid(h) || integer(h) != 2)
        return false;
    const int count = at<uint16_t>(h + 4);
    if ((count != 136 && count != 127) || count > s.bones)
        return false;
    const unsigned parents = at<uint16_t>(h + 8);
    if (parents != 16 + 36u * count)
        return false;
    const unsigned path[] = {0, 1, 2, 10, 11, 12, 28, 29, 116, 120};
    const uint32_t keys[] = {0xef20c9c2u, 0xaa2b2c62u, 0x6c4064afu, 0x75c3257au, 0x75c3257bu,
                             0x75c3257cu, 0x036223abu, 0xec373eacu, 0x5ada4772u, 0xf2648178u};
    for (unsigned i = 0; i < 10; ++i) {
        if (at<uint32_t>(h + 16 + 36 * path[i] + 28) != keys[i])
            return false;
        const unsigned parent = i == 0 ? 255 : i >= 8 ? 29 : path[i - 1];
        if (at<uint8_t>(h + parents + path[i]) != parent)
            return false;
    }
    Matrix neck = root;
    if (s.poseMode == 1)
        neck = matrix(data + 28 * 48);
    else
        for (unsigned i = 0; i < 7; ++i)
            neck = compose(neck, matrix(data + path[i] * 48));
    Matrix head = matrix(data + 29 * 48), l = matrix(data + 116 * 48), r = matrix(data + 120 * 48);
    if (!s.poseMode) {
        head = compose(neck, head);
        l = compose(head, l);
        r = compose(head, r);
    }
    const Vec3 nv = translation(neck), hv = translation(head), lv = translation(l), rv = translation(r);
    const Vec3 eyes = mul(add(lv, rv), .5f);
    if (!distance(nv, hv, .045f, .19f) || !distance(lv, rv, .025f, .115f) ||
        !distance(eyes, hv, .045f, .18f) || !distance(eyes, s.root, .15f, 2.6f))
        return false;
    if (ptr(g + 0x10) != p || ptr(p + 0x20) != data || integer(p + 0xb4) != s.poseMode ||
        ptr(p + 0x10) != skel)
        return false;
    s.neck = nv;
    s.head = hv;
    s.eyes = eyes;
    return true;
}
inline void motion(Sample &s) {
    const Addr a = s.actor;
    // 537580 / 2FAA80: include enter and exit transitions, not just drivers.
    const Addr vehicle = body(ptr(a + 0x78), a);
    if (vehicle && integer(vehicle + 0x20) != 0)
        s.flags |= Vehicle;
    // 540F30 includes other paired animations. Suppressing those is intentional.
    if (component(a, tag("cSimpleSyncAnimControlComponent")))
        s.flags |= Grappled;
    const Addr rag = body(ptr(a + 0x50), a);
    if (rag) {
        const int n = integer(rag + 0xac);
        if (n == 5 || n == 6 || n == 8 || n == 9 || n == 10)
            s.flags |= Ragdoll;
    }
    // The current state of each animation partition follows 9DFCB0.
    const Addr graph = body(ptr(a + 0x48), a);
    if (graph)
        for (unsigned i = 0; i < 8; ++i) {
            const Addr layer = ptr(graph + 0x40 + 8 * i);
            if (!valid(layer))
                continue;
            const Addr state = ptr(layer);
            if (!valid(state))
                continue;
            const uint32_t key = at<uint32_t>(state + 0x10);
            s.animation[i] = key;
            if (key == 0x6bccb09du || key == 0xaa4d452du)
                s.flags |= Rolling;
        }
}
inline bool sample(Addr base, Sample &s) {
    if (!valid(base) || integer(base + 0x199de14) != 1) {
        s.flags |= Inactive;
        return false;
    }
    if (at<uint8_t>(base + 0x1832200)) {
        s.flags |= Cinematic;
        return false;
    }
    const Addr root = ptr(base + 0x169b318);
    if (!valid(root))
        return false;
    const Addr game = ptr(root + 8);
    if (!valid(game))
        return false;
    const Addr slots = ptr(game + 0x128);
    const unsigned index = at<uint32_t>(base + 0x181a1f4);
    if (!valid(slots) || index >= 4)
        return false;
    Addr player = 0, slot = 0;
    for (unsigned i = 0; i < 4; ++i) {
        const Addr e = slots + 0x288 + 8 * i, pl = ptr(e);
        if (!pl)
            continue;
        if (!valid(pl))
            return false;
        const Addr actor = ptr(pl + 8);
        if (!actor)
            continue;
        if (player || !valid(actor) || at<uint32_t>(pl + 0xd4) != index)
            return false;
        slot = e;
        player = pl;
        s.actor = actor;
    }
    if (!player)
        return false;
    s.id = ptr(s.actor + 16);
    const Addr t = component(s.actor, tag("cDynamicTransformComponent")), g = ptr(s.actor + 8);
    Matrix m{};
    if (!t || !world(base, g, t, s, m))
        return false;
    motion(s);
    if (!s.flags) {
        s.tracked = pose(base, g, s, m);
        s.equipped = selected(root, s.actor, s.id);
    }
    return ptr(root + 8) == game && ptr(game + 0x128) == slots && ptr(slot) == player &&
           ptr(player + 8) == s.actor && ptr(s.actor + 16) == s.id && ptr(s.actor + 8) == g &&
           ptr(base + 0x169b318) == root && at<uint32_t>(base + 0x181a1f4) == index &&
           integer(base + 0x199de14) == 1 && !at<uint8_t>(base + 0x1832200);
}
} // namespace detail
// false means there is no reliable single-player sample. A set flags bit
// means the original game should own that shot. tracked distinguishes the
// eye-bone midpoint from the stable standing reference.
inline bool read(Addr base, Sample &out) noexcept {
    Sample next{};
    next.poseMode = -1;
    __try {
        const bool ok = detail::sample(base, next);
        if (!ok)
            next.flags |= Inactive;
        out = next;
        return ok;
    } __except (EXCEPTION_EXECUTE_HANDLER) {
        out = Sample{};
        out.flags = Inactive;
        out.poseMode = -1;
        return false;
    }
}
} // namespace dr3eye
