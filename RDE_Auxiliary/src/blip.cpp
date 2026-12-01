// BlipCtrl: hide the blips of peds by model hash or by pointer, plus the UI-tick hook.
// Legacy: Init_BlipCtrl 0x180002A20, BlipCtrl_Callback 0x1800029B0, stub 0x18000D000, Stub_Blip_2 0x18000D288.
#include "rde.h"
#include <set>
#include <intrin.h>

constexpr int PED_MODELINFO = 0x20, MODELINFO_HASH = 0x18;   // Legacy ASI data 0x180012096 / 0x18001209E

static bool g_ready;                   // byte_180012420
static bool g_enabled;                 // byte_180012038 (SetBlipControlEnabled)
static std::set<uint32_t> g_hashes;    // Block
static std::set<uint64_t> g_pointers;  // qword_180012438
static SRWLOCK g_lock = SRWLOCK_INIT;

extern "C" {
    void* g_tramp_B1; void* g_skip_B1; void* g_tramp_B2;
    void Stub_B1(); void Stub_B2();
}

// B_1 E0x12c9ec4, in the per-ped blip loop: true skips the ped (no blip).
extern "C" bool H_B1(void* ped) {
    if (!g_enabled || !ped) return false;
    uint8_t* mi = *(uint8_t**)((uint8_t*)ped + PED_MODELINFO);
    uint32_t hash = mi ? *(uint32_t*)(mi + MODELINFO_HASH) : 0;
    AcquireSRWLockShared(&g_lock);
    bool hide = (mi && g_hashes.count(hash)) || g_pointers.count((uint64_t)ped);
    ReleaseSRWLockShared(&g_lock);
    return hide;
}

// B_2 E0x12cab80: runs every UI frame on the game's main thread. The original only calls the empty
// OncePerUiTick; this port also takes the main thread's TLS here (Legacy took it in the N_1 hook).
extern "C" void H_B2() {
    if (!g_mainTls) g_mainTls = __readgsqword(0x58);
    OncePerUiTick();
}

// OncePerUiTick itself is in stubs_enh.asm (it must stay hookable by EasyHook).

void Blip_Connect() {}   // sub_180002980 sets an unused byte
void Blip_Disconnect() {
    g_enabled = false;
    AcquireSRWLockExclusive(&g_lock);
    g_hashes.clear();
    g_pointers.clear();
    ReleaseSRWLockExclusive(&g_lock);
}

// ---------------------------------------------------------------- exports
RDE_EXPORT bool IsBlipControlEnabled() { return g_ready && g_enabled; }
RDE_EXPORT bool SetBlipControlEnabled(bool on) { if (!g_ready) return false; g_enabled = on; return true; }

RDE_EXPORT bool SuppressBlipsForHash(uint32_t hash) {
    if (!g_ready) return false;
    AcquireSRWLockExclusive(&g_lock);
    g_hashes.insert(hash);
    ReleaseSRWLockExclusive(&g_lock);
    return true;
}

RDE_EXPORT bool UnsuppressBlipsForHash(uint32_t hash) {
    if (!g_ready) return false;
    AcquireSRWLockExclusive(&g_lock);
    g_hashes.erase(hash);
    ReleaseSRWLockExclusive(&g_lock);
    return true;
}

RDE_EXPORT bool SuppressBlipsForPointer(void* p) {
    if (!g_ready) return false;
    AcquireSRWLockExclusive(&g_lock);
    g_pointers.insert((uint64_t)p);
    ReleaseSRWLockExclusive(&g_lock);
    return true;
}

RDE_EXPORT bool ClearBlipSuppressionList() {
    if (!g_ready) return false;
    AcquireSRWLockExclusive(&g_lock);
    g_hashes.clear();
    ReleaseSRWLockExclusive(&g_lock);
    return true;
}

RDE_EXPORT bool ClearBlipPointerSuppressionList() {
    if (!g_ready) return false;
    AcquireSRWLockExclusive(&g_lock);
    g_pointers.clear();
    ReleaseSRWLockExclusive(&g_lock);
    return true;
}

// ---------------------------------------------------------------- init
bool Init_BlipCtrl() {
    g_enabled = false;
    // mov eax,[r15+0x1098]; mov ecx,eax; shl ecx,0x12; cmp ecx,0x1fffffff; jg <next ped>
    uint8_t* b1 = FindUnique("B_1", "41 8b 87 98 10 00 00 89 c1 c1 e1 12 81 f9 ff ff ff 1f 7f ?? 41 f6 87 6d 14 00 00 04");
    uint8_t* b2 = FindUnique("B_2", "56 57 48 83 ec 58 0f 29 74 24 40 48 89 d7 48 89 ce e8 ?? ?? ?? ??");
    if (!b1 || !b2) return false;
    g_skip_B1 = b1 + 20 + (int8_t)b1[19];   // the jg target
    static const Ins L1[] = { {7, I_PLAIN}, {2, I_PLAIN}, {3, I_PLAIN}, {6, I_PLAIN} };
    static const Ins L2[] = { {1, I_PLAIN}, {1, I_PLAIN}, {4, I_PLAIN}, {5, I_PLAIN}, {3, I_PLAIN} };
    if (!DetourSite("B_1", b1, L1, countof(L1), (void*)Stub_B1, &g_tramp_B1)) return false;
    if (!DetourSite("B_2", b2, L2, countof(L2), (void*)Stub_B2, &g_tramp_B2)) return false;
    g_ready = true;
    return true;
}
