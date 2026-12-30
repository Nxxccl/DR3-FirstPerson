#pragma once
// DR3-PC x64, verified in this game's local build. This header only samples
// camera data. The caller owns thread timing, version checks, the local player
// selection and any changes to its own render copy. No game code is called.
#include <cstdint>
#include <cmath>

namespace dr3fp {
using Address = std::uintptr_t;
inline constexpr Address viewFovCall = 0x8A6B0A; // viewport+0x20 -> vertical degrees
inline constexpr Address viewFovFn = 0xD9B710;
inline constexpr int mainId = 11;
struct Vec3 {
    float x, y, z;
};
struct Frame {
    Address view, actor, dir, manager, behavior;
    int mode, input;
    Vec3 root, head, position, forward, up;
    float verticalFov;
    bool headValid;
    const char *status;
};
namespace detail {
template <class T> inline T load(Address a) { return *reinterpret_cast<const volatile T *>(a); }
inline Address ptr(Address a) { return load<Address>(a); }
inline int i32(Address a) { return load<std::int32_t>(a); }
inline float f32(Address a) { return load<float>(a); }
inline Vec3 xyz(Address a) { return {f32(a), f32(a + 4), f32(a + 8)}; }
inline bool sane(Vec3 v) {
    return std::abs(v.x) < 100000.f && std::abs(v.y) < 100000.f && std::abs(v.z) < 100000.f;
}
inline bool unit(Vec3 v) {
    float l = v.x * v.x + v.y * v.y + v.z * v.z;
    return l > 0.8f && l < 1.2f;
}
// Equivalent to the head lookup in the native 0x944440 camera behavior.
// 0x845972 defines BONE_HEAD as 8, which is mapped per actor to a bone index.
inline bool headOf(Address actor, Address player, Vec3 root, Vec3 &head) {
    const auto def = ptr(actor);
    const auto asset = def ? ptr(def + 8) : 0;
    const auto map = asset ? ptr(asset + 0x30) : 0;
    const auto skel = ptr(player + 0x78);
    if (!map || !skel || !ptr(skel + 0x28))
        return false;
    const int bone = i32(map + 0x2A8 + 8 * 4);
    const int count = i32(skel + 0x1C);
    const auto matrices = ptr(skel + 0x20);
    if (!matrices || bone < 0 || bone >= count || count > 2048)
        return false;
    const auto m = matrices + static_cast<Address>(bone) * 0x30;
    const Vec3 h{f32(m + 0x0C), f32(m + 0x1C), f32(m + 0x2C)};
    if (!sane(h) || ptr(player + 0x78) != skel || ptr(skel + 0x20) != matrices)
        return false;
    const float dx = h.x - root.x, dz = h.z - root.z, dy = h.y - root.y;
    // Reject unloaded/bad poses. A low posture can still produce a useful head.
    if (dx * dx + dz * dz > 4.f || dy < 0.20f || dy > 2.8f)
        return false;
    head = h;
    return true;
}
inline const char *get(Address base, Address game, Address pl, Frame &f) {
    if (!game || !pl || ptr(base + 0x1756C48) != game)
        return "game";
    const Address scene = ptr(game + 0x120);
    const Address ai = scene ? ptr(scene + 0x110) : 0;
    const Address av = ai ? ptr(ai + 0x18) : 0;
    const Address mgr = av ? ptr(av + 0x58) : 0;
    f.manager = mgr;
    if (!mgr || ptr(mgr) != base + 0x12F7F98 || ptr(mgr + 0x10) != scene)
        return "manager";
    f.input = i32(base + 0x199DE14);
    f.mode = i32(mgr + 0x18);
    if (f.input != 1)
        return "input";
    // Native camera state 2 is on foot, 3 is gun aim. Other states belong
    // to vehicles, overrides, scripted cameras, etc.
    if (f.mode != 2 && f.mode != 3)
        return "mode";
    const Address views = ptr(game + 0x128);
    f.view = views ? ptr(views + 8 * mainId) : 0;
    if (!f.view || i32(f.view + 8) != mainId)
        return "view";
    f.dir = game + 0x1C8;
    const Address dir = f.dir;
    if (!load<unsigned char>(dir + 0x539) || ptr(dir + 0x5E8))
        return "override";
    const int active = i32(dir + 0x528);
    if (active != 0 && active != 1)
        return "index";
    f.behavior = ptr(dir + 0x90 + static_cast<Address>(active) * 0x250);
    if (!f.behavior || f.behavior != ptr(mgr + 0x20))
        return "behavior";
    if (f.mode == 2 && f.behavior != ptr(mgr + 0x30))
        return "onfoot";
    f.actor = ptr(pl + 8);
    if (!f.actor || i32(pl + 0xD4) != i32(base + 0x181A1F4))
        return "player";
    const auto node = ptr(f.actor + 0x18);
    if (!node || i32(node) != i32(base + 0x1820774))
        return "transform";
    const auto handle = ptr(node + 8);
    const auto transform = handle && i32(handle + 0x10) > 0 ? ptr(handle + 8) : 0;
    const auto pose = transform ? ptr(transform + 0x20) : 0;
    if (!pose)
        return "pose";
    f.root = xyz(pose + 4);
    f.position = xyz(dir + 0x10);
    f.forward = xyz(dir + 0x1C);
    f.up = xyz(dir + 0x28);
    f.verticalFov = f32(dir + 0x34);
    if (!sane(f.root) || !sane(f.position) || !unit(f.forward) || !unit(f.up) ||
        !(f.verticalFov > 2.f && f.verticalFov < 160.f))
        return "frustum";
    f.headValid = headOf(f.actor, pl, f.root, f.head);
    if (ptr(game + 0x120) != scene || ptr(pl + 8) != f.actor || i32(mgr + 0x18) != f.mode ||
        i32(dir + 0x528) != active || i32(base + 0x199DE14) != f.input)
        return "transition";
    return nullptr;
}
} // namespace detail
inline bool sample(Address base, Address game, Address pl, Frame &out) noexcept {
    out = {};
#if defined(_MSC_VER) && defined(_WIN64)
    __try {
#endif
        out.status = detail::get(base, game, pl, out);
        return out.status == nullptr;
#if defined(_MSC_VER) && defined(_WIN64)
    } __except (1) {
        out.status = "unloaded";
        return false;
    }
#endif
}
} // namespace dr3fp
