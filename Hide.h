#pragma once
#include <cstdint>

// DR3 PC 1.0.0.6, x64. All helpers are read-only. The caller is responsible
// for validating the game build and gating by the current first-person view.
// No clothing, inventory, material or visibility data is written.
namespace dr3hide {
using Address = std::uintptr_t;
using U32 = std::uint32_t;
static_assert(sizeof(Address) == 8, "Only the x64 game is supported");

constexpr Address ClothingModelRva = 0x6b60;
using ClothingModelFn = void *(__fastcall *)(void *, int, int);

inline bool DrawingClothing(Address returnRva) noexcept {
    // Every site tests RAX==0 and skips the absent slot normally.
    return returnRva == 0x56871f || returnRva == 0x56da9f || returnRva == 0x582bfc ||
           returnRva == 0x58add5;
}
inline bool HeadSlot(int slot) noexcept { return slot >= 3 && slot <= 5; }
inline bool Ptr(Address p) noexcept { return p >= 0x10000 && p < 0x00007fffffff0000ull; }
template <class T> inline T Load(Address address) noexcept {
    return *reinterpret_cast<const volatile T *>(address);
}
inline Address P(Address address) noexcept { return Load<Address>(address); }

// Single active pawn only. Actor +0x60 holds an actor-component handle, not
// the component itself. Called entirely inside the guarded functions below.
inline Address SingleActorComponent(Address image) noexcept {
    if (!Ptr(image) || Load<int>(image + 0x199de14) != 1)
        return 0;
    const int index = Load<int>(image + 0x181a1f4);
    if (index < 0 || index >= 4)
        return 0;
    const Address root = P(image + 0x169b318);
    if (!Ptr(root))
        return 0;
    const Address world = P(root + 8);
    if (!Ptr(world))
        return 0;
    const Address local = P(world + 0x128);
    if (!Ptr(local))
        return 0;
    Address player = 0, actor = 0;
    for (int i = 0; i < 4; ++i) {
        const auto entry = P(local + 0x288 + 8 * i);
        if (!entry)
            continue;
        if (!Ptr(entry))
            return 0;
        const auto obj = P(entry + 8);
        if (!obj)
            continue;
        if (!Ptr(obj) || actor || Load<int>(entry + 0xd4) != index)
            return 0;
        player = entry;
        actor = obj;
    }
    if (!actor)
        return 0;
    const auto handle = P(actor + 0x60);
    if (!Ptr(handle) || Load<int>(handle + 0x10) <= 0)
        return 0;
    const auto body = P(handle + 8);
    if (!Ptr(body) || P(body + 8) != actor || P(player + 8) != actor || P(actor + 0x60) != handle ||
        P(handle + 8) != body || P(image + 0x169b318) != root)
        return 0;
    return body;
}

// Preferred path. Pass _ReturnAddress() captured inside the detour itself.
// Return nullptr for a true result, forward to ClothingModelFn otherwise.
// +0x1d0 manager: 0x58ac33. Slot owners: 0x6ae0. Slots 3/4/5: 0x5ce035.
// 0x6b60 resolves *(manager + 0x368 + 0x60*(playerSlot*7+part)).
inline bool ShouldHideClothing(Address image, const void *manager, int playerSlot, int part,
                               const void *caller) noexcept {
    const auto mgr = reinterpret_cast<Address>(manager);
    if (!HeadSlot(part) || playerSlot < 0 || playerSlot >= 4 || !Ptr(mgr) ||
        !DrawingClothing(reinterpret_cast<Address>(caller) - image))
        return false;
    __try {
        const Address body = SingleActorComponent(image);
        if (!body)
            return false;
        const auto resources = P(image + 0x16f2720);
        if (!Ptr(resources) || P(resources + 0x1d0) != mgr)
            return false;
        return P(mgr + 0x4ec8 + 8 * playerSlot) == body;
    } __except (1) {
        return false;
    }
}
} // namespace dr3hide
