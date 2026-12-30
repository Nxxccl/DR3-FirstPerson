#ifdef NDEBUG
#undef NDEBUG
#endif
#define NOMINMAX
#include "Optics.h"
#include <cassert>
#include <cstdio>
#include <cstring>
static void testEquipped() {
    // Local fixture for the two object handles and an unselected slot.
    using namespace dr3eye::detail;
    alignas(16) unsigned char data[4096]{};
    const auto root = reinterpret_cast<uintptr_t>(data);
    const auto player = root + 0x100, manager = root + 0x200, pool = root + 0x300;
    const auto item = root + 0x400, bag = root + 0x600, owner = root + 0x800, def = root + 0x900;
    auto put = [](uintptr_t loc, auto val) { std::memcpy((void *)loc, &val, sizeof(val)); };
    auto attach = [&](uintptr_t obj, uintptr_t part, uint32_t key) {
        put(obj + 0x18, part - 64);
        put(part - 64, key);
        put(part - 56, part - 32);
        put(part - 24, part);
        put(part - 16, 1);
        put(part + 8, obj);
    };
    const uint64_t id = 0x00010000000000dfULL, held = 0x0000000000123334ULL;
    put(root + 0x10, manager);
    put(manager + 0x80, pool);
    put(pool, item);
    put(pool + 16, 1);
    put(player + 16, id);
    put(item + 16, held);
    put(item, def);
    put(def + 0x2c, 474938438u);
    attach(player, bag, tag("cInventoryComponent"));
    attach(item, owner, tag("cInventoriedComponent"));
    put(owner + 16, id);
    put(bag + 0xe0, 8);
    put(bag + 0xe8, 8);
    put(bag + 0xec, 7);
    put(bag + 0x20 + 7 * 16, held);
    auto current = [&] { return selected(root, player, id); };
    assert(current() == 474938438u);
    put(bag + 0xec, 0);
    assert(!current()); // shield stowed
    put(bag + 0xec, -1);
    assert(!current());
    put(bag + 0xec, 8);
    assert(!current());
    put(bag + 0xec, 7);
    put(owner + 16, id + 1);
    assert(!current());
    put(owner + 16, id);
    put(item + 16, held + 1);
    assert(!current()); // reused object
    put(item + 16, held);
    put(def + 0x2c, 1331108449u);
    assert(current() == 1331108449u);
    put(bag + 0xe8, 13);
    assert(!current());
    puts("PASS selected shield only, unequipped, invalid slot, wrong owner and stale object");
}
int main() {
    testEquipped();
    dr3fp::Frame f{};
    dr3eye::Sample p{};
    optics::Camera c;
    optics::Config cfg;
    f.actor = p.actor = 1;
    p.id = 1;
    f.mode = 2;
    f.input = 1;
    p.tracked = true;
    f.up = {0, 1, 0};
    f.forward = {0, 0, 1};
    f.position = {-.4f, 1.6f, -2.f};
    p.eyes = {.08f, 1.68f, .12f};
    optics::Lens v{};
    assert(c.calculate(f, p, 1., cfg, v));
    assert(v.origin.y > 1.6f && v.origin.y < 1.72f && v.degrees == 69.f);
    f.mode = 3;
    for (int i = 0; i < 60; ++i)
        assert(c.calculate(f, p, 1. + .01 * i, cfg, v));
    assert(fabsf(v.degrees - 55.f) < .01f);
    assert(fabsf(optics::dot(v.up, v.front)) < .0001f);
    auto target = optics::add(f.position, optics::scale(f.forward, cfg.aimRange));
    assert(optics::dot(v.front, optics::normal(optics::sub(target, v.origin))) > .99999f);
    f.mode = 2;
    // Eye samples from the local blast and get-up animation.
    for (float h : {.72f, .30f, .26f, .49f, .62f, .63f, 1.02f, 1.06f, 1.18f, 1.24f, 1.30f}) {
        p.eyes.y = h;
        assert(!c.calculate(f, p, 2., cfg, v));
    }
    p.eyes.y = 1.55f;
    assert(!c.calculate(f, p, 2.10, cfg, v));
    assert(!c.calculate(f, p, 2.17, cfg, v));
    assert(c.calculate(f, p, 2.26, cfg, v));
    for (int m : {0, 1, 4, 5, 6}) {
        f.mode = m;
        assert(!c.calculate(f, p, 3., cfg, v));
    }
    f.mode = 2;
    for (unsigned vbit = 1; vbit <= 32; vbit *= 2) {
        p.flags = vbit;
        assert(!c.calculate(f, p, 4., cfg, v));
    }
    p.flags = 0;
    p.actor = 3;
    assert(!c.calculate(f, p, 4., cfg, v));
    p.actor = 1;
    f.position = {111, 111, 111};
    assert(!c.calculate(f, p, 4., cfg, v));
    // Same standing pose with a bare hand, a shield, then a ranged weapon.
    f.position = {-.4f, 1.6f, -2.f};
    p.eyes = {.01f, 1.64f, .18f};
    p.head = {.01f, 1.59f, .08f};
    p.equipped = 0;
    assert(c.calculate(f, p, 5., cfg, v));
    auto native = v;
    for (uint32_t key : {474938438u, 412568923u, 1331108449u, 673692940u}) {
        optics::Camera other;
        p.equipped = key;
        assert(other.calculate(f, p, 6., cfg, v));
        assert(v.origin.x < native.origin.x - .01f && v.origin.x > native.origin.x - .055f);
        assert(v.origin.y > native.origin.y + .06f && v.origin.y < native.origin.y + .10f);
        assert(v.front.x == native.front.x && v.front.y == native.front.y && v.degrees == native.degrees);
        p.equipped = 56078879;
        for (int i = 0; i < 36; ++i)
            assert(other.calculate(f, p, 6.01 + i / 60., cfg, v));
        assert(optics::sq(optics::sub(native.origin, v.origin)) < 1e-6f);
    }
    // During a sprint, even a sudden forward bend between frames must remain
    // behind the near plane. Test turns, different frame rates and two shields.
    for (int rate : {30, 60, 120})
        for (unsigned weapon : {0u, 474938438u, 1331108449u}) {
            optics::Camera sprint;
            p.equipped = weapon;
            for (int i = 0; i < 250; i++) {
                float a = i * .072f, lean = .375f + .14f * std::sin(a * 4.f);
                p.eyes = {.03f * std::cos(2.f * a), 1.46f + .05f * std::sin(a * 8.f), lean};
                p.head = {p.eyes.x, p.eyes.y - .04f, lean - .102f};
                f.forward = optics::normal({std::sin(a), -.25f, std::cos(a)});
                assert(sprint.calculate(f, p, 7. + i / double(rate), cfg, v));
                auto head = optics::xyz(p.head);
                assert(optics::dot(optics::sub(head, v.origin), v.front) + .216f < v.nearPlane);
                assert(v.nearPlane >= .15f && v.nearPlane <= .29f);
            }
        }
    // Simulate abrupt starts on the landing, including a downward view.
    for (float pitch : {-.92f, -.67f, -.35f, 0.f, .35f}) {
        optics::Camera stairs;
        f.forward = {0, pitch, sqrtf(1 - pitch * pitch)};
        f.up = {0, f.forward.z, -pitch};
        p.equipped = 0;
        p.eyes = {0, 1.685f, .15f};
        p.head = {0, 1.635f, .058f};
        assert(stairs.calculate(f, p, 30., cfg, v));
        for (int turn = 0; turn < 32; ++turn) {
            float z = .47f + .046f * std::cos(turn * .52f);
            p.eyes = {.04f, 1.44f, z};
            p.head = {.04f, 1.40f, z - .095f};
            assert(stairs.calculate(f, p, 30. + (turn + 1) / 120., cfg, v));
            assert(optics::dot(optics::sub(optics::xyz(p.head), v.origin), v.front) + .216f <
                   v.nearPlane);
        }
    }
    puts("PASS military shield, riot shield, no bleed after switching, sprint and turn at 30/60/120 Hz");
    puts("PASS eye position, aim ray, reduced head movement, blast, roll, get-up, vehicle and mode "
         "fallback");
}
