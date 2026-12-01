// NativeAddr + NativeHooks: entity handles, the main-thread TLS, script natives and the per-script model swaps
// ("script edits" configured in SixStarResponse's ScriptReplacementSets.xml).
// Legacy: Init_NativeAddr 0x1800057E0, Hook_NativeAddr 0x180005A00, sub_180007180 (hook install), handlers
// 0x180005D60..0x180007410.
//
// N_1: Legacy hooked the game's native registration (0x1675ce4) to collect hash -> handler and the main thread's TLS.
// Enhanced registers natives the same way (rage::scrCommandHash, s_CommandHash), but nothing there is worth hooking,
// so this port reads the finished table instead: N_1 finds the bucket array through the script-program native
// resolver (scrThread::Validate inlined, which does the same lookup), and BuildNativeTable walks it the first time a
// hash is asked for (ConnectSSR, long after registration). The TLS is taken in the UI tick (blip.cpp).
#include "rde.h"
#include <map>
#include <vector>
#include <psapi.h>
#include <intrin.h>

namespace game {
    int (*GetScriptGuid)(void*);
    void (*ResetDefaultMotivation)(void*);
    void* (*GetModelInfo)(uint32_t, uint32_t*);
    bool (*IsModelIndexValid)(uint32_t*);
    void (*SetIntelHash)(void*, uint32_t);
    void* (*GetActiveThread)();
    uint8_t** commandBuckets;   // s_CommandHash.m_Buckets[256]
}

// ---------------------------------------------------------------- main-thread TLS
uint64_t g_mainTls;   // Legacy qword_180012588 (set in Hook_NativeAddr); here set by the blip UI tick (H_B2)

TlsSwap::TlsSwap() : saved(__readgsqword(0x58)) { if (g_mainTls) __writegsqword(0x58, g_mainTls); }
TlsSwap::~TlsSwap() { __writegsqword(0x58, saved); }

// ---------------------------------------------------------------- native table (N_1)
static std::map<uint64_t, void*> g_nativeByHash;   // qword_1800125A0
static std::map<void*, uint64_t> g_hashByNative;   // qword_1800125B0

// rage::scrCommandHash<scrCmd>::Bucket, same layout as Legacy:
//   +0x00 sysObfuscated<Bucket*>  next      +0x10 scrCmd Data[7]
//   +0x48 sysObfuscated<u32>      count     +0x54 sysObfuscated<u64> hashes[7] (0x10 each)
// sysObfuscated<T,false> is { u32 data[sizeof T / 4]; u32 xor; u32 mutate; }, each word = data ^ xor ^ (u32)this.
static uint32_t ObfGet32(const uint8_t* p) {
    return *(const uint32_t*)p ^ *(const uint32_t*)(p + 4) ^ (uint32_t)(uintptr_t)p;
}
static uint64_t ObfGet64(const uint8_t* p) {
    uint32_t x = *(const uint32_t*)(p + 8) ^ (uint32_t)(uintptr_t)p;
    return (uint64_t)(*(const uint32_t*)p ^ x) | ((uint64_t)(*(const uint32_t*)(p + 4) ^ x) << 32);
}

static void BuildNativeTable() {
    if (!game::commandBuckets || !g_nativeByHash.empty()) return;
    size_t buckets = 0;
    for (int b = 0; b < 256; b++) {
        int guard = 0;
        for (const uint8_t* k = game::commandBuckets[b]; k && guard < 4096; k = (const uint8_t*)ObfGet64(k), guard++) {
            buckets++;
            uint32_t n = ObfGet32(k + 0x48);
            if (n > 7) { Log("NativeAddr: bad bucket count %u at %p\n", n, k); break; }
            for (uint32_t i = 0; i < n; i++) {
                uint64_t hash = ObfGet64(k + 0x54 + 0x10 * i);
                void* handler = *(void* const*)(k + 0x10 + 8 * i);
                g_nativeByHash[hash] = handler;
                g_hashByNative[handler] = hash;
            }
        }
    }
    Log("NativeAddr: %zu natives in %zu buckets\n", g_nativeByHash.size(), buckets);
}

// ---------------------------------------------------------------- exports
RDE_EXPORT int GetHandleFromAddress(void* entity) {
    if (!game::GetScriptGuid || !entity) return 0;
    TlsSwap tls;
    return game::GetScriptGuid(entity);
}

RDE_EXPORT int64_t GetActiveThread() {
    return game::GetActiveThread ? (int64_t)game::GetActiveThread() : 0;
}

RDE_EXPORT void ResetPedRelationshipGroup(void* ped) {
    if (!ped || !game::ResetDefaultMotivation) return;
    if (void* intel = PedIntel(ped)) game::ResetDefaultMotivation(intel);
}

// ScriptHookV keeps (original hash, current hash) pairs; walk forward from the original until a hash the game
// registered. Same scan as Legacy.
RDE_EXPORT uint64_t TranslateHash(uint64_t hash) {
    BuildNativeTable();
    if (g_nativeByHash.empty()) return 0;
    HMODULE shv = GetModuleHandleW(L"ScriptHookV.dll");
    MODULEINFO mi{};
    if (!shv || !K32GetModuleInformation(GetCurrentProcess(), shv, &mi, sizeof mi)) return 0;
    uint64_t* p = (uint64_t*)mi.lpBaseOfDll;
    size_t n = mi.SizeOfImage / 8;
    bool found = false;
    for (size_t i = 0; i < n; i++) {
        uint64_t v = p[i];
        if (!found) { if (v != hash) continue; found = true; }
        if (g_nativeByHash.count(v)) return v;
        if (!v) return 0;
    }
    return 0;
}

RDE_EXPORT void* GetNativeAddress(uint64_t hash) {
    auto it = g_nativeByHash.find(TranslateHash(hash));
    return it == g_nativeByHash.end() ? nullptr : it->second;
}

// ---------------------------------------------------------------- native call context
struct NativeCtx {             // rage::scrNativeCallContext: return pointer, argument count, arguments
    uint64_t* ret;
    uint32_t argc;
    uint64_t* args;
    uint32_t dataCount;
    uint8_t pad[0xE0];         // vector scratch space; Enhanced's context is larger than Legacy's
};
typedef void (*NativeHandler)(NativeCtx*);

static NativeHandler o_GetEntityModel, o_RequestModel, o_HasModelLoaded, o_SetModelNoLongerNeeded,
    o_SetPedModelSuppressed, o_IsVehicleModel, n_GetHashOfThisScriptName;
static bool g_hooksOn;         // byte_1800125C0

static uint32_t CurrentScriptHash() {   // sub_180007490
    if (!GetActiveThread() || !n_GetHashOfThisScriptName) return 0;
    uint64_t out = 0;
    NativeCtx c{};
    c.ret = &out;
    n_GetHashOfThisScriptName(&c);
    return (uint32_t)out;
}

// ---------------------------------------------------------------- per-script tables
struct EntityModelScript { int script; std::vector<std::pair<uint32_t, uint32_t>> swaps; };   // 32-byte entries
struct ModelListScript { int script; std::map<uint32_t, std::vector<uint32_t>> models; };       // 24-byte entries
static std::vector<EntityModelScript> g_getEntityModel;   // qword_180012630
static std::vector<ModelListScript> g_isEntityModel;      // qword_180012660 (IS_VEHICLE_MODEL)
static std::vector<ModelListScript> g_modelMgmt;          // qword_180012648 (REQUEST/HAS/SET_..)

static const std::vector<uint32_t>* FindModels(std::vector<ModelListScript>& t, uint32_t model) {
    if (t.empty()) return nullptr;
    int script = (int)CurrentScriptHash();
    for (auto& s : t) {
        if (s.script != script) continue;
        auto it = s.models.find(model);
        return it == s.models.end() ? nullptr : &it->second;
    }
    return nullptr;
}

// ---------------------------------------------------------------- handlers
static void H_GetEntityModel(NativeCtx* c) {              // sub_180007410
    o_GetEntityModel(c);
    if (!g_hooksOn) return;
    uint32_t model = (uint32_t)*c->ret;
    int script = (int)CurrentScriptHash();
    for (auto& s : g_getEntityModel) {
        if (s.script != script || s.swaps.empty()) continue;
        bool hit = false;
        for (auto& p : s.swaps) if (p.first == model) { model = p.second; hit = true; break; }
        if (hit) break;
    }
    *c->ret = model;
}

static void H_IsVehicleModel(NativeCtx* c) {              // sub_180005D60
    auto* list = FindModels(g_isEntityModel, (uint32_t)c->args[1]);
    if (!list) { o_IsVehicleModel(c); return; }
    uint64_t vehicle = c->args[0];
    bool any = false;
    for (uint32_t m : *list) {
        c->args[1] = m;
        c->args[0] = vehicle;
        o_IsVehicleModel(c);
        if (any || (uint8_t)*c->ret) any = true;
    }
    *c->ret = any;
}

static void H_HasModelLoaded(NativeCtx* c) {              // sub_180005E90
    auto* list = FindModels(g_modelMgmt, (uint32_t)c->args[0]);
    if (!list) { o_HasModelLoaded(c); return; }
    bool all = true;
    for (uint32_t m : *list) {
        c->args[0] = m;
        o_HasModelLoaded(c);
        all = all && (uint8_t)*c->ret;
    }
    *c->ret = all;
}

static void ForEachMapped(NativeCtx* c, NativeHandler orig) {   // sub_180005FB0 / 0x1800060B0 / 0x1800061B0
    auto* list = FindModels(g_modelMgmt, (uint32_t)c->args[0]);
    if (!list) { orig(c); return; }
    for (uint32_t m : *list) { c->args[0] = m; orig(c); }
}
static void H_RequestModel(NativeCtx* c) { ForEachMapped(c, o_RequestModel); }
static void H_SetModelNoLongerNeeded(NativeCtx* c) { ForEachMapped(c, o_SetModelNoLongerNeeded); }
static void H_SetPedModelSuppressed(NativeCtx* c) { ForEachMapped(c, o_SetPedModelSuppressed); }

// ---------------------------------------------------------------- entries
RDE_EXPORT void AddGetEntityModelEntry(int script, uint32_t from, uint32_t to) {
    Log("Adding %x: %x -> %x\n", script, from, to);
    for (auto& s : g_getEntityModel) {
        if (s.script != script) continue;
        for (auto& p : s.swaps) if (p.first == from) { p.second = to; return; }
        s.swaps.push_back({ from, to });
        return;
    }
    g_getEntityModel.push_back({ script, { { from, to } } });
}

static void AddModelList(std::vector<ModelListScript>& t, int script, uint32_t from, uint32_t count, const uint32_t* to) {
    std::vector<uint32_t> v;
    for (uint32_t i = 0; i < count; i++) v.push_back(to[i]);
    for (auto& s : t) if (s.script == script) { s.models[from] = v; return; }
    ModelListScript s{ script, {} };
    s.models[from] = v;
    t.push_back(s);
}
RDE_EXPORT void AddIsEntityModelEntry(int script, uint32_t from, uint32_t count, const uint32_t* to) {
    AddModelList(g_isEntityModel, script, from, count, to);
}
RDE_EXPORT void AddModelManagementEntry(int script, uint32_t from, uint32_t count, const uint32_t* to) {
    AddModelList(g_modelMgmt, script, from, count, to);
}

RDE_EXPORT void ClearGetEntityModelScripts() { Log("Clear scripts\n"); g_getEntityModel.clear(); }
RDE_EXPORT void ClearIsEntityModelEntries() { g_isEntityModel.clear(); }
RDE_EXPORT void ClearModelManagementEntries() { g_modelMgmt.clear(); }

// ---------------------------------------------------------------- install (ConnectSSR) / uninstall
struct NativeHook { uint64_t hash; const char* name; void* detour; NativeHandler* orig; uint8_t* at; };
static NativeHook g_nativeHooks[] = {
    { 0x9F47B058362C84B5, "GET_ENTITY_MODEL", (void*)H_GetEntityModel, &o_GetEntityModel },
    { 0x963D27A58DF860AC, "REQUEST_MODEL", (void*)H_RequestModel, &o_RequestModel },
    { 0x98A4EB5D89A0C952, "HAS_MODEL_LOADED", (void*)H_HasModelLoaded, &o_HasModelLoaded },
    { 0xE532F5D78798DAAB, "SET_MODEL_AS_NO_LONGER_NEEDED", (void*)H_SetModelNoLongerNeeded, &o_SetModelNoLongerNeeded },
    { 0xE163A4BCE4DE6F11, "SET_PED_MODEL_IS_SUPPRESSED", (void*)H_SetPedModelSuppressed, &o_SetPedModelSuppressed },
    { 0x423E8DE37D934D89, "IS_VEHICLE_MODEL", (void*)H_IsVehicleModel, &o_IsVehicleModel },
};

bool NativeHooks_Install() {   // sub_180007180
    n_GetHashOfThisScriptName = (NativeHandler)GetNativeAddress(0x8A1C8B1738FFE87E);
    if (!n_GetHashOfThisScriptName) return false;
    for (auto& h : g_nativeHooks) {
        h.at = (uint8_t*)GetNativeAddress(h.hash);
        if (!h.at) return false;
    }
    for (auto& h : g_nativeHooks) {
        if (*h.orig) continue;   // already installed by an earlier ConnectSSR
        if (!HookFunctionAuto(h.name, h.at, h.detour, (void**)h.orig)) { h.at = nullptr; return false; }
        Log("%s hook successful\n", h.name);
    }
    g_hooksOn = true;
    return true;
}

void NativeHooks_Uninstall() {   // sub_1800073A0
    for (auto& h : g_nativeHooks) {
        if (h.at && *h.orig && UnhookFunction(h.at)) *h.orig = nullptr;
    }
    ClearGetEntityModelScripts();
    g_hooksOn = false;
}

bool Init_NativeHooks() { g_hooksOn = false; return true; }

// ---------------------------------------------------------------- init
bool Init_NativeAddr() {
    bool ok = true;
    auto need = [&](void* p, const char* what) { if (!p) { Log("NativeAddr: %s not found\n", what); ok = false; } return p; };
    game::GetScriptGuid = (int (*)(void*))need(
        FindUnique("N_2", "56 57 48 83 ec 28 48 89 cf 48 8d 71 10 8b 15 ?? ?? ?? ??"), "N_2 GetScriptGuid");
    if (uint8_t* p = (uint8_t*)need(FindUnique("N_3", "e8 ?? ?? ?? ?? 49 8b 86 00 fe ff ff"), "N_3 call"))
        game::ResetDefaultMotivation = (void (*)(void*))Rel32Target(p, 1, 5);
    game::GetModelInfo = (void* (*)(uint32_t, uint32_t*))need(
        FindUnique("N_4", "44 0f b7 15 ?? ?? ?? ?? 45 85 d2 74 ?? 49 89 d0 4c 8b 1d ?? ?? ?? ??"), "N_4 GetModelInfo");
    game::IsModelIndexValid = (bool (*)(uint32_t*))need(
        FindUnique("N_5", "8b 15 ?? ?? ?? ?? 0f b7 01 3d ff ff 00 00 b9 ff ff ff ff 0f 45 c8 e9 ?? ?? ?? ?? 90 63 e1"),
        "N_5 IsModelIndexValid");
    game::SetIntelHash = (void (*)(void*, uint32_t))need(
        FindUnique("N_6", "56 57 48 83 ec 28 89 d6 48 89 cf 89 d1 e8 ?? ?? ?? ??"), "N_6 SetIntelHash");
    game::GetActiveThread = (void* (*)())need(
        FindUnique("N_7", "8b 05 ?? ?? ?? ?? 65 48 8b 0c 25 58 00 00 00 48 8b 04 c1 48 8b 80 a0 07 00 00 c3"),
        "N_7 GetActiveThread");
    // N_1: scrProgram native resolver; `lea r9, s_CommandHash.m_Buckets` then `lea r10, <unregistered-native stub>`.
    if (uint8_t* p = (uint8_t*)need(FindUnique("N_1",
            "4c 8d 0d ?? ?? ?? ?? 4c 8d 15 ?? ?? ?? ?? 45 31 f6 eb ?? 0f 1f 40 00 48 8b 54 17 10"), "N_1 command hash"))
        game::commandBuckets = (uint8_t**)Rel32Target(p, 3, 7);
    return ok;
}
