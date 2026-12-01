// Spotlights: per-model searchlight settings. Legacy: Init_Spotlights 0x180008D80, Hook_Spotlights 0x180008CB0,
// AddSearchlightInfo / ApplySearchlightInfoToModel / ReplaceSearchlightInfo.
// Enhanced inlines the getter (L_1) into two callers, so besides the function hook there are two mid-function
// detours (Stub_SpotA / Stub_SpotB) that run the same lookup.
#include "rde.h"
#include <map>
#include <vector>
#include <string.h>
#include <stdlib.h>

constexpr size_t SEARCHLIGHT_INFO = 0x58;   // Legacy size; the Enhanced struct size is not checked
// vehicle -> model info at +0x20, model hash at +0x18 (Legacy; the +0x20 read also appears at E0xee3ed9)
constexpr int VEH_MODELINFO = 0x20, MODELINFO_HASH = 0x18;

static bool g_ready;                        // byte_1800126CC
static bool g_connected;                    // byte_1800126CD
static std::vector<void*> g_infos;          // qword_1800126D8
static std::map<uint32_t, void*> g_byModel; // qword_1800126F0
static SRWLOCK g_lock = SRWLOCK_INIT;

static void* (*o_L1)(void* vehicle);

extern "C" {
    void* g_tramp_SpotA; void* g_resume_SpotA; void* g_tramp_SpotB; void* g_resume_SpotB;
    void Stub_SpotA(); void Stub_SpotB();
}

static void* Lookup(void* vehicle, bool* hasModel) {
    *hasModel = false;
    if (!vehicle) return nullptr;
    uint8_t* mi = *(uint8_t**)((uint8_t*)vehicle + VEH_MODELINFO);
    if (!mi) return nullptr;
    *hasModel = true;
    uint32_t hash = *(uint32_t*)(mi + MODELINFO_HASH);
    AcquireSRWLockShared(&g_lock);
    auto it = g_byModel.find(hash);
    void* r = it == g_byModel.end() ? nullptr : it->second;
    ReleaseSRWLockShared(&g_lock);
    return r;
}

static void* Hook_L1(void* vehicle) {
    if (!g_connected) return o_L1(vehicle);
    bool hasModel;
    void* r = Lookup(vehicle, &hasModel);
    if (!hasModel) return nullptr;          // as the original: no vehicle or no model info -> 0
    return r ? r : o_L1(vehicle);
}

// The inlined copies: a custom info replaces the result, otherwise the game's own code runs.
extern "C" void* H_SpotInline(void* vehicle) {
    if (!g_connected) return nullptr;
    bool hasModel;
    return Lookup(vehicle, &hasModel);
}

void Spotlights_Connect(bool on) { g_connected = on; }

// ---------------------------------------------------------------- exports
RDE_EXPORT int AddSearchlightInfo(const void* info) {
    if (!g_ready || !info) return 0;
    void* p = malloc(SEARCHLIGHT_INFO);
    if (!p) return 0;
    memcpy(p, info, SEARCHLIGHT_INFO);
    AcquireSRWLockExclusive(&g_lock);
    g_infos.push_back(p);
    int n = (int)g_infos.size();
    ReleaseSRWLockExclusive(&g_lock);
    return n;
}

RDE_EXPORT bool ApplySearchlightInfoToModel(uint32_t modelHash, int index) {
    if (!g_ready) return false;
    AcquireSRWLockExclusive(&g_lock);
    bool ok = true;
    if (index > 0) {
        if ((size_t)index <= g_infos.size()) g_byModel[modelHash] = g_infos[index - 1];
        else ok = false;
    } else {
        g_byModel.erase(modelHash);
    }
    ReleaseSRWLockExclusive(&g_lock);
    return ok;
}

RDE_EXPORT bool ReplaceSearchlightInfo(int index, const void* info) {
    if (!g_ready || !info || index < 1) return false;
    AcquireSRWLockExclusive(&g_lock);
    bool ok = (size_t)index <= g_infos.size() && g_infos[index - 1];
    if (ok) memcpy(g_infos[index - 1], info, SEARCHLIGHT_INFO);
    ReleaseSRWLockExclusive(&g_lock);
    return ok;
}

// ---------------------------------------------------------------- init
bool Init_Spotlights() {
    // L_1 E0xee3740: test rcx,rcx; je; mov eax,[rcx+0xc28]; cmp eax,0xd; lea rcx,[rip+x]
    uint8_t* l1 = FindUnique("L_1", "48 85 c9 74 ?? 8b 81 28 0c 00 00 83 f8 0d 48 8d 0d ?? ?? ?? ??");
    // E0xe22160 in E0xe219d0: vehicle r15, result rdi, the inlined code ends at +0x2a
    uint8_t* a = FindUnique("SpotA", "41 8b 87 28 0c 00 00 83 f8 0d 48 8d 0d ?? ?? ?? ?? 48 8d 15 ?? ?? ?? ?? 48 0f 44 d1 83 f8 08 48 8d 3d");
    // E0xee3ea2 in E0xee3e10: vehicle rdi (may be 0), result rbx, the inlined code ends at +0x37
    uint8_t* b = FindUnique("SpotB", "48 85 ff 74 ?? 8b 87 28 0c 00 00 83 f8 0d 48 8d 0d ?? ?? ?? ?? 48 8d 15 ?? ?? ?? ?? 48 0f 44 d1 83 f8 08 48 8d 1d");
    if (!l1 || !a || !b) return false;
    // A ends with cmovne rdi,rdx; B with cmovne rbx,rdx, jmp over the null-vehicle default, lea rbx,[default]
    if (!BytesAre(a + 0x26, "48 0f 45 fa") || !BytesAre(b + 0x2a, "48 0f 45 da eb 07 48 8d 1d")) {
        Log("Spotlights: inline layout changed\n");
        return false;
    }
    static const Ins LL1[] = { {3, I_PLAIN}, {2, I_JCC8}, {6, I_PLAIN}, {3, I_PLAIN} };
    static const Ins LA[] = { {7, I_PLAIN}, {3, I_PLAIN}, {7, I_RIPLEA} };
    static const Ins LB[] = { {3, I_PLAIN}, {2, I_JCC8}, {6, I_PLAIN}, {3, I_PLAIN} };
    if (!HookFunction("L_1", l1, LL1, countof(LL1), (void*)Hook_L1, (void**)&o_L1)) return false;
    g_resume_SpotA = a + 0x2a;
    g_resume_SpotB = b + 0x37;
    if (!DetourSite("SpotA", a, LA, countof(LA), (void*)Stub_SpotA, &g_tramp_SpotA)) return false;
    if (!DetourSite("SpotB", b, LB, countof(LB), (void*)Stub_SpotB, &g_tramp_SpotB)) return false;
    g_ready = true;
    return true;
}
