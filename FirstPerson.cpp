// DR3 First Person. Adjust the local player's render view only.
// The camera director, mission logic, assets and saves stay native.
#define NOMINMAX
#include <windows.h>
#include <intrin.h>
#include <atomic>
#include <cwchar>
#include <cstring>
#include <reshade.hpp>
#include <MinHook.h>
#include "Optics.h"
#include "Hide.h"

extern "C" {
__declspec(dllexport) const char *NAME = "DR3 First Person";
__declspec(dllexport) const char *DESCRIPTION =
    "First-person on foot in Dead Rising 3. Press F11 to toggle. By Nxxccl.";
}
namespace {
static bool isGame() {
    wchar_t path[32768];
    const DWORD n = GetModuleFileNameW(nullptr, path, 32768);
    if (!n || n >= 32768)
        return false;
    const wchar_t *file = std::wcsrchr(path, L'\\');
    return !_wcsicmp(file ? file + 1 : path, L"deadrising3.exe");
}
using Ptr = uintptr_t;
using GetFov = float(__fastcall *)(void *);
static Ptr base = 0;
static GetFov gameFov = nullptr;
static dr3hide::ClothingModelFn gameClothing = nullptr;
static std::atomic<bool> wanted{false}, showing{false};
static HWND window = nullptr;
static bool started = false, failed = false;
static optics::Config cfg;
static thread_local optics::Camera lens;
static bool allowed(HWND w) {
    DWORD pid = 0;
    wchar_t cls[96] = {};
    if (!w || !GetWindowThreadProcessId(w, &pid) || pid != GetCurrentProcessId() ||
        !GetClassNameW(w, cls, 96) || wcscmp(cls, L"DeadRising2WindowClass"))
        return false;
    base = Ptr(GetModuleHandleW(nullptr));
    __try {
        if (!base)
            return false;
        const auto dos = reinterpret_cast<const IMAGE_DOS_HEADER *>(base);
        if (dos->e_magic != IMAGE_DOS_SIGNATURE || dos->e_lfanew <= 0 || dos->e_lfanew > 0x100000)
            return false;
        auto nt = (IMAGE_NT_HEADERS *)(base + dos->e_lfanew);
        return nt->Signature == IMAGE_NT_SIGNATURE &&
               nt->OptionalHeader.Magic == IMAGE_NT_OPTIONAL_HDR64_MAGIC &&
               nt->FileHeader.Machine == IMAGE_FILE_MACHINE_AMD64 &&
               nt->OptionalHeader.SizeOfImage > 0x199de18 &&
               !memcmp((void *)(base + dr3fp::viewFovCall),
                       "\xe8\x01\x4c\x4f\x00\x48\x8d\x4f\x20\xf3\x0f\x11\x43\x70", 14) &&
               !memcmp((void *)(base + dr3fp::viewFovFn), "\xf3\x0f\x10\x41\x2c\xc3", 6) &&
               !memcmp((void *)(base + dr3hide::ClothingModelRva),
                       "\x49\x63\xc0\x4c\x63\xca\x4d\x6b\xc9\x07\x4c\x03\xc8\x4b", 14);
    } __except (1) {
        return false;
    }
}
static double timeSeconds() {
    LARGE_INTEGER t, f;
    QueryPerformanceCounter(&t);
    QueryPerformanceFrequency(&f);
    return double(t.QuadPart) / f.QuadPart;
}
static bool sample(void *context, dr3fp::Frame &frame, dr3eye::Sample &player) noexcept {
    __try {
        if (!dr3eye::read(base, player) || player.flags) {
            frame.status = "actor";
            return false;
        }
        Ptr pl = dr3hide::SingleActorComponent(base);
        Ptr game = dr3fp::detail::ptr(base + 0x1756c48);
        if (!dr3fp::sample(base, game, pl, frame))
            return false;
        if (frame.view + 0x20 != Ptr(context) || frame.actor != player.actor) {
            frame.status = "view identity";
            return false;
        }
        return true;
    } __except (1) {
        frame.status = "transition";
        return false;
    }
}
static float __fastcall viewFov(void *context) {
    if (Ptr(_ReturnAddress()) != base + dr3fp::viewFovCall + 5)
        return gameFov(context);
    if (!wanted.load(std::memory_order_relaxed)) {
        showing = false;
        lens.reset();
        return gameFov(context);
    }
    dr3fp::Frame frame{};
    dr3eye::Sample player{};
    optics::Lens out{};
    bool use = sample(context, frame, player) && lens.calculate(frame, player, timeSeconds(), cfg, out);
    if (!use) {
        showing = false;
        if (player.flags & (dr3eye::Grappled | dr3eye::Ragdoll | dr3eye::Rolling))
            lens.down(player.id);
        else
            lens.reset();
        return gameFov(context);
    }
    // This is the frame-local copy that the game has just populated for
    // viewport 11. Rebuild the view matrix from the new orthonormal basis.
    auto view = static_cast<unsigned char *>(context);
    memcpy(view + 0x08, &out.origin, sizeof(out.origin));
    memcpy(view + 0x14, &out.front, sizeof(out.front));
    memcpy(view + 0x20, &out.up, sizeof(out.up));
    memcpy(view + 0x2c, &out.degrees, 4);
    memcpy(view + 0x30, &out.nearPlane, 4);
    view[0x38] = 0;
    showing = true;
    return out.degrees;
}
static void *__fastcall clothing(void *manager, int actor, int slot) {
    if (showing.load(std::memory_order_relaxed) &&
        dr3hide::ShouldHideClothing(base, manager, actor, slot, _ReturnAddress())) {
        return nullptr;
    }
    return gameClothing(manager, actor, slot);
}
static bool begin() {
    if (started)
        return true;
    if (failed)
        return false;
    failed = true;
    if (MH_Initialize() != MH_OK)
        return false;
    void *f = (void *)(base + dr3fp::viewFovFn);
    void *h = (void *)(base + dr3hide::ClothingModelRva);
    if (MH_CreateHook(f, (void *)&viewFov, (void **)&gameFov) != MH_OK ||
        MH_CreateHook(h, (void *)&clothing, (void **)&gameClothing) != MH_OK ||
        MH_QueueEnableHook(f) != MH_OK || MH_QueueEnableHook(h) != MH_OK || MH_ApplyQueued() != MH_OK) {
        MH_Uninitialize();
        return false;
    }
    started = true;
    failed = false;
    return true;
}
static void set(bool on) {
    if (on && !begin()) {
        reshade::log::message(reshade::log::level::warning, "DR3 view unavailable on this build.");
        return;
    }
    wanted = on;
    if (!on)
        showing = false;
    reshade::log::message(reshade::log::level::info, on ? "DR3 view: eyes" : "DR3 view: native");
}
static void render(reshade::api::effect_runtime *rt) {
    if (!window || !rt || rt->get_hwnd() != window)
        return;
    // ReShade routes key events to the runtime's window. Read the toggle
    // and its modifiers from that same input queue.
    if (rt->is_key_pressed(VK_F11) && !IsIconic(window) && !rt->is_key_down(VK_CONTROL) &&
        !rt->is_key_down(VK_SHIFT) && !rt->is_key_down(VK_MENU) && !rt->is_key_down(VK_LWIN) &&
        !rt->is_key_down(VK_RWIN))
        set(!wanted.load());
}
static void init(reshade::api::swapchain *s, bool) {
    auto w = static_cast<HWND>(s->get_hwnd());
    if (!window && w) {
        if (!allowed(w)) {
            reshade::log::message(
                reshade::log::level::warning,
                "DR3 First Person: unrecognized window or game build. No camera changes applied.");
            return;
        }
        window = w;
        reshade::log::message(reshade::log::level::info,
                              "DR3 First Person 1.0.0 ready. Press F11 in gameplay.");
    }
}
static void stop(reshade::api::swapchain *s, bool resizing) {
    if (resizing || !window || s->get_hwnd() != window)
        return;
    wanted = false;
    showing = false;
    if (started) {
        MH_DisableHook(MH_ALL_HOOKS);
        MH_Uninitialize();
        started = false;
    }
    failed = false;
    window = nullptr;
}
} // namespace
BOOL APIENTRY DllMain(HMODULE m, DWORD event, LPVOID) {
    if (event == DLL_PROCESS_ATTACH) {
        if (!isGame() || !reshade::register_addon(m))
            return FALSE;
        reshade::register_event<reshade::addon_event::init_swapchain>(init);
        reshade::register_event<reshade::addon_event::destroy_swapchain>(stop);
        reshade::register_event<reshade::addon_event::reshade_present>(render);
    } else if (event == DLL_PROCESS_DETACH)
        reshade::unregister_addon(m);
    return TRUE;
}
