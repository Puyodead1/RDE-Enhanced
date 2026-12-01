// DispatchCtrl: dispatched-entity and roadblock queues, dispatch type suppression, helicopter pilot override,
// wanted score, manager tasks and orders. Legacy: Init_DispatchCtrl 0x1800043E0 and the exports around it.
#include "rde.h"
#include <deque>
#include <map>
#include <string.h>
#include <stdlib.h>

// ---------------------------------------------------------------- resolved game addresses
namespace game {
    void** dispatchServices;
    static void* (*CreateTaskMoreBasic)(void* ped, void* ped2, uint8_t flag);   // D_E  E0x1b37c90
    static void* (*CreateTaskBasic)(void* ped, void* ped2);                     // D_F  E0x1b38b70
    static bool (*AreaCheck)(void* params, void* area);                        // D_H  E0x163a460
    static float* areaCheckRadius;                                             // D_H_f E0x4717c14
    static int* wantedLevelGlobal;                                             // D_EH fn+0x1b
    static int* wantedScoreGlobal;                                             // D_EH fn+0xfc
    static void* orderVtableType2;                                             // E0x26710a0
}

// Offsets that have no Enhanced pattern of their own; each one was read off the Enhanced code it names.
static int g_intelTaskOff = 0x368;            // D_E call site (+8 / +15): [intel+0x368], [intel+0x370]
static int g_intelTaskSub = 8;                // 0x370 - 0x368
constexpr int SVC_AREA = 0xb0;                // D_H area: lea rdx,[rsi+0xb0] at E0x12e7ad6
constexpr int PLAYERINFO = 0x10a8, WANTED = 0x830, WANTED_SCORE = 0x20;   // S_4 call site E0x12cab91 / Legacy D_I
// UNVERIFIED for Enhanced (kept from Legacy 3889): dispatch service vtable slots and the order request layout.
constexpr int VT_ISACTIVE = 0x10, VT_ISBLOCKED = 0x18, VT_SUPPRESS = 0x30, VT_ADDORDER = 0x40;
constexpr int NUM_SERVICES = 17;

static const uint32_t SUPPRESS_CODE = 0xCCC3C031;   // xor eax,eax; ret; int3 written over the service function

// ---------------------------------------------------------------- state
static bool g_connected;                       // byte_1800124B8
static int g_lastVehicleSetHash;               // dword_180012494
static uint32_t g_nextPilotModel = 0xFFFFFFFF; // dword_180012008
static uint32_t g_savedCode[NUM_SERVICES];     // xmmword_180012450.. (SUPPRESS_CODE = not saved)
static SRWLOCK g_qLock = SRWLOCK_INIT;

struct DispatchEntity { int handle, type, vehicle, tag; };
#pragma pack(push, 1)
struct RoadblockData {                         // 0xb4 bytes, layout read by SixStarResponse AuxRoadblockData
    uint8_t isSpikeStrip, pedCount, vehicleCount, propCount;
    int peds[4];                               // +0x04
    int vehicles[4];                           // +0x14
    int objects[5];                            // +0x24
    int target;                                // +0x38
    float distance;                            // +0x3c
    uint8_t center[16];                        // +0x40
    uint8_t spawnPoints[0x60];                 // +0x50
    int vehicleSetHash;                        // +0xb0
};
#pragma pack(pop)
static_assert(sizeof(RoadblockData) == 0xb4, "roadblock size");
static std::deque<DispatchEntity> g_entities;
static std::deque<RoadblockData> g_roadblocks;

extern "C" {
    void* g_tramp_D665; void* g_tramp_D562; void* g_tramp_D406; void* g_tramp_D261; void* g_resume_D240;
    void Stub_D665(); void Stub_D562(); void Stub_D406(); void Stub_D261(); void Stub_D240();
}
static int64_t (*o_Fn1)(void* a1, void* a2);
static void* (*o_Fn2)(uint32_t a1, uint32_t model, uint8_t a3);
static uint64_t (*o_EH)(int level);

// ---------------------------------------------------------------- helpers
void* game::FindIncidentForPed(int service, void* ped) {
    if (!dispatchServices) return nullptr;
    uint8_t* svc = (uint8_t*)dispatchServices[service];
    if (!svc) return nullptr;
    void** list = *(void***)(svc + 0x10);
    uint16_t n = *(uint16_t*)(svc + 0x18);
    if (!list) return nullptr;
    for (uint16_t i = 0; i < n; i++)
        if (list[i] && *(void**)((uint8_t*)list[i] + 0x18) == ped) return list[i];
    return nullptr;
}

static void* ServiceFn(int type, int slot) {
    if (!game::dispatchServices || type < 0 || type >= NUM_SERVICES) return nullptr;
    void** svc = (void**)game::dispatchServices[type];
    if (!svc || !*svc) return nullptr;
    return *(void**)((uint8_t*)*svc + slot);
}

static void SetCopPedType27(void* ped) {
    uint32_t& t = PedTypeField(ped);
    t = (t & 0xFFE03FFF) | 0x6C000;
    if (game::ResetDefaultMotivation) game::ResetDefaultMotivation(PedIntel(ped));
    if (game::SetIntelHash) game::SetIntelHash(PedIntel(ped), 0x98787966);
}

// ---------------------------------------------------------------- callbacks (Legacy Dispatch_Callback1/2)
static void Callback1(void* ent, int type, void* ent2, bool tagged) {
    if (!ent || !g_connected) return;
    int h = GetHandleFromAddress(ent);
    if (!h) return;
    DispatchEntity e{ h, type, ent2 ? GetHandleFromAddress(ent2) : 0, tagged ? g_lastVehicleSetHash : 0 };
    AcquireSRWLockExclusive(&g_qLock);
    g_entities.push_back(e);
    ReleaseSRWLockExclusive(&g_qLock);
}

static void Callback2(uint8_t* obj, int id, const uint8_t* buf) {
    if (!obj || !g_connected) return;
    RoadblockData r{};
    r.isSpikeStrip = id == 2;
    // Enhanced order object: each array moved +8 against Legacy
    r.pedCount = obj[0x58];
    r.vehicleCount = obj[0x30];
    r.propCount = obj[0x88];
    for (int i = 0; i < (int8_t)r.pedCount && i < 4; i++) r.peds[i] = GetHandleFromAddress(((void**)(obj + 0x38))[i]);
    for (int i = 0; i < (int8_t)r.vehicleCount && i < 4; i++) r.vehicles[i] = GetHandleFromAddress(((void**)(obj + 0x10))[i]);
    for (int i = 0; i < (int8_t)r.propCount && i < 5; i++) r.objects[i] = GetHandleFromAddress(((void**)(obj + 0x60))[i]);
    r.target = GetHandleFromAddress(*(void**)(obj + 0xa0));
    r.distance = *(float*)(obj + 0xb4);
    memcpy(r.center, obj + 0x90, 16);
    memcpy(r.spawnPoints, buf, 0x60);
    r.vehicleSetHash = g_lastVehicleSetHash;
    AcquireSRWLockExclusive(&g_qLock);
    g_roadblocks.push_back(r);
    ReleaseSRWLockExclusive(&g_qLock);
}

// ---------------------------------------------------------------- stub handlers (stubs_enh.asm)
extern "C" void H_D665(void* ped, int type) {
    Callback1(ped, type, nullptr, true);
    SetCopPedType27(ped);
}
extern "C" void H_D562(void* veh, int type) { Callback1(veh, type, nullptr, true); }
extern "C" void H_D406(void* ped, uint8_t* rec) {
    int type = *(int*)(rec + 0x20);
    Callback1(ped, type, *(void**)rec, false);
    if (type == 2 || type == 12) SetCopPedType27(ped);
}
extern "C" void H_D261(void* obj, const uint8_t* buf) {
    if (!obj) return;
    int id = *(void**)obj == game::orderVtableType2 ? 2 : 1;   // Enhanced lost the id register; the vtable gives it
    Callback2((uint8_t*)obj, id, buf);
}
extern "C" void H_D240(void* ped) {
    uint32_t& t = PedTypeField(ped);
    if ((t & PEDTYPE_MASK) == 0x18000) return;
    t = (t & 0xFFE03FFF) | 0x18000;   // ped type 6 (cop)
    CreateMoreBasicManagerTaskForPed(ped);
}

// ---------------------------------------------------------------- function hooks
static int64_t Hook_Fn1(void* a1, void* a2) {
    if (!g_connected) return o_Fn1(a1, a2);
    if (!*(int*)((uint8_t*)a2 + 8)) return 1;
    int64_t r = o_Fn1(a1, a2);
    return (int)r ? r : 2;
}

static void* Hook_Fn2(uint32_t a1, uint32_t model, uint8_t a3) {
    if (!g_connected) return o_Fn2(a1, model, a3);
    uint32_t pilot = g_nextPilotModel;
    g_nextPilotModel = 0xFFFFFFFF;
    uint32_t idx = model;
    if (game::IsModelIndexValid && game::IsModelIndexValid(&idx)) {
        if (pilot == 0xFFFFFFFF) return o_Fn2(a1, model, a3);
        uint32_t p = pilot;
        if (game::IsModelIndexValid(&p)) return o_Fn2(a1, pilot, a3);
    }
    return nullptr;
}

static uint64_t Hook_EH(int level) {
    uint64_t r = o_EH(level);
    if (*game::wantedLevelGlobal == 5) *game::wantedScoreGlobal = 99999;
    return r;
}

// ---------------------------------------------------------------- connect
void Dispatch_Connect() { g_connected = true; }
void Dispatch_Disconnect() {
    g_connected = false;
    for (int i = 0; i < NUM_SERVICES; i++) {
        void* fn = ServiceFn(i, VT_SUPPRESS);
        if (fn && g_savedCode[i] != SUPPRESS_CODE) WriteBytes(fn, &g_savedCode[i], 4);
    }
}

// ---------------------------------------------------------------- exports
RDE_EXPORT bool GetNextDispatchEntity(DispatchEntity* out) {
    if (!out) return false;
    AcquireSRWLockExclusive(&g_qLock);
    bool ok = !g_entities.empty();
    if (ok) { *out = g_entities.front(); g_entities.pop_front(); }
    ReleaseSRWLockExclusive(&g_qLock);
    return ok;
}

RDE_EXPORT RoadblockData* GetNextRoadblock() {
    AcquireSRWLockExclusive(&g_qLock);
    RoadblockData* r = nullptr;
    if (!g_roadblocks.empty() && (r = (RoadblockData*)malloc(sizeof(RoadblockData)))) {
        *r = g_roadblocks.front();
        g_roadblocks.pop_front();
    }
    ReleaseSRWLockExclusive(&g_qLock);
    return r;
}

RDE_EXPORT void ReleaseStructure(void* p, unsigned type) {
    if (type <= 1 && p) free(p);
}

RDE_EXPORT void SetLastVehicleSetHash(int h) { g_lastVehicleSetHash = h; }

RDE_EXPORT uint32_t SetNextHelicopterPilot(uint32_t hash) {
    if (!hash) { g_nextPilotModel = 0xFFFFFFFF; return 0xFFFFFFFF; }
    g_nextPilotModel = ModelIndexForHash(hash);
    return g_nextPilotModel;
}

RDE_EXPORT bool IsDispatchTypeEnabled(int type) {
    if (!game::dispatchServices || type < 0 || type >= NUM_SERVICES) return false;
    void** svc = (void**)game::dispatchServices[type];
    if (!svc || !*svc) return false;
    auto isActive = *(bool (**)(void*))((uint8_t*)*svc + VT_ISACTIVE);
    auto isBlocked = *(bool (**)(void*))((uint8_t*)*svc + VT_ISBLOCKED);
    return isActive(svc) && !isBlocked(svc);
}

RDE_EXPORT bool IsDispatchTypeSuppressed(int type) {
    uint32_t* fn = (uint32_t*)ServiceFn(type, VT_SUPPRESS);
    return fn && *fn == SUPPRESS_CODE;
}

RDE_EXPORT bool SetDispatchTypeSuppressed(int type, bool suppressed) {
    uint32_t* fn = (uint32_t*)ServiceFn(type, VT_SUPPRESS);
    if (!fn || !g_game.InExec(fn)) return false;
    uint32_t& saved = g_savedCode[type];
    if (!suppressed) {
        if (saved == SUPPRESS_CODE) return false;
        return WriteBytes(fn, &saved, 4);
    }
    if (saved == SUPPRESS_CODE) saved = *fn;
    return WriteBytes(fn, &SUPPRESS_CODE, 4);
}

RDE_EXPORT int GetPlayerWantedScore() {
    uint8_t* ped = game::GetLocalPlayerPed ? (uint8_t*)game::GetLocalPlayerPed() : nullptr;
    uint8_t* info = ped ? *(uint8_t**)(ped + PLAYERINFO) : nullptr;
    return info ? *(int*)(info + WANTED + WANTED_SCORE) : -1;
}

RDE_EXPORT void SetPlayerWantedScore(int score) {
    uint8_t* ped = game::GetLocalPlayerPed ? (uint8_t*)game::GetLocalPlayerPed() : nullptr;
    uint8_t* info = ped ? *(uint8_t**)(ped + PLAYERINFO) : nullptr;
    if (info) *(int*)(info + WANTED + WANTED_SCORE) = score;
}

static void GiveManagerTask(uint8_t* ped, void* task) {
    uint8_t* mgr = (uint8_t*)PedIntel(ped) + g_intelTaskOff;
    void** tree = *(void***)(mgr + g_intelTaskSub);
    (*(void (**)(void*, void*, int, int))((uint8_t*)*tree + 0x40))(tree, task, 4, 0);
    (*(void (**)(void*))((uint8_t*)*(void**)mgr + 0x38))(mgr);
}

RDE_EXPORT void CreateBasicManagerTaskForPed(void* ped) {
    if (!ped || !game::CreateTaskBasic) return;
    GiveManagerTask((uint8_t*)ped, game::CreateTaskBasic(ped, ped));
}

RDE_EXPORT void CreateMoreBasicManagerTaskForPed(void* ped) {
    if (!ped || !game::CreateTaskMoreBasic) return;
    GiveManagerTask((uint8_t*)ped, game::CreateTaskMoreBasic(ped, ped, 0));
}

RDE_EXPORT void CreateOrderForPed(void* ped) {
    if (!ped || !game::dispatchServices) return;
    uint32_t t = PedTypeField(ped) & PEDTYPE_MASK;
    int service;
    if (t == 0x6C000) service = 4;                       // ped type 27
    else if (t == 0x74000 || t == 0x18000) service = 1;  // 29, 6
    else return;
    void* inc = game::FindIncidentForPed(service, game::GetLocalPlayerPed ? game::GetLocalPlayerPed() : nullptr);
    if (!inc) return;
    uint8_t* svc = (uint8_t*)game::dispatchServices[service];
    if (!svc) return;
    if (uint8_t* entry = (uint8_t*)game::FindServiceEntry(inc)) {
        // Legacy helper 0x624fcc, inlined in Enhanced at E0x12e7ad6
        struct { uint32_t id; float radius; float angle; uint32_t pad; } p{ *(uint32_t*)(entry + 0x70), *game::areaCheckRadius, 3.14159274f, 0 };
        game::AreaCheck(&p, svc + SVC_AREA);
    }
    if (!*(void**)svc) return;
    uint64_t order[18] = {};
    order[0] = (uint64_t)ped;
    order[16] = 1;
    order[17] = 1;
    TlsSwap tls;
    (*(void (**)(void*, void*, void*))((uint8_t*)*(void**)svc + VT_ADDORDER))(svc, inc, order);
}

// ---------------------------------------------------------------- init
bool Init_DispatchCtrl() {
    for (auto& s : g_savedCode) s = SUPPRESS_CODE;
    bool ok = true;
    auto need = [&](void* p, const char* what) { if (!p) { Log("DispatchCtrl: %s not found\n", what); ok = false; } return p; };

    if (uint8_t* p = (uint8_t*)need(FindUnique("D_list", "48 8d 2d ?? ?? ?? ?? eb ?? 0f 1f 80 00 00 00 00 48 83 c3 08"), "D_list"))
        game::dispatchServices = (void**)Rel32Target(p, 3, 7);

    uint8_t* d665 = (uint8_t*)need(FindUnique("D_665", "80 8a 69 14 00 00 80 49 63 8d 80 00 00 00 8d 69 01"), "D_665");
    uint8_t* d562 = (uint8_t*)need(FindUnique("D_562", "80 8f 69 09 00 00 08 80 a7 6f 09 00 00 ef"), "D_562");
    uint8_t* d406 = (uint8_t*)need(FindUnique("D_406", "4a 8b 44 2f 30 46 8b 4c 2f 24 4a 8b 54 2f 18"), "D_406");
    uint8_t* d240 = (uint8_t*)need(FindUnique("D_240", "b8 ff 3f e0 ff 23 83 98 10 00 00 4c 8d 76 38 0d 00 80 01 00 89 83 98 10 00 00 48 8b 03"), "D_240");
    uint8_t* d261 = (uint8_t*)need(FindUnique("D_261", "48 89 f0 0f 28 b4 24 80 00 00 00 0f 28 bc 24 90 00 00 00 48 81 c4 a0 00 00 00"), "D_261");
    // lea rbx,[rip+x] = type-2 order vtable, in the same function 0xb4 bytes before the D_261 site (E0x12e9fda)
    uint8_t* vt2 = d261 && BytesAre(d261 - 0xb4, "48 8d 1d") ? d261 - 0xb4 : nullptr;
    need(vt2, "order vtable lea");
    uint8_t* fn1 = (uint8_t*)need(FindUnique("D_fn1", "41 57 41 56 41 55 41 54 56 57 55 53 48 83 ec 38 48 89 d6 c7 44 24 20 ff ff 00 00"), "D_fn1");
    uint8_t* fn2 = (uint8_t*)need(FindUnique("D_fn2", "56 57 53 48 83 ec 30 44 89 c3 89 d6 89 cf"), "D_fn2");
    uint8_t* de = (uint8_t*)need(FindUnique("D_E", "e8 ?? ?? ?? ?? 48 8d bb 68 03 00 00 48 8b 8b 70 03 00 00 48 8b 29 48 89 c2 41 b8 04 00 00 00 45 31 c9 ff 55 40 48 8b 83 68 03 00 00 48 89 f9"), "D_E");
    uint8_t* dejcc = (uint8_t*)need(FindUnique("D_E_jcc", "0f 85 ?? ?? ?? ?? 4c 8d 77 10 4c 89 f1"), "D_E jcc");
    uint8_t* df = (uint8_t*)need(FindUnique("D_F", "41 56 56 57 53 48 83 ec 28 48 89 d7 48 89 ce f6 82 4b 14 00 00 40"), "D_F");
    uint8_t* dh = (uint8_t*)need(FindUnique("D_H", "56 57 53 48 81 ec d0 00 00 00 44 0f 29 8c 24 c0 00 00 00 44 0f 29 84 24 b0 00 00 00 0f 29 bc 24 a0 00 00 00 0f 29 b4 24 90 00 00 00 66 83 39 ff"), "D_H");
    uint8_t* dhf = (uint8_t*)need(FindUnique("D_H_f", "f3 0f 10 05 ?? ?? ?? ?? f3 0f 11 44 24 54 48 8d 4c 24 50 e8 ?? ?? ?? ?? 84 c0 0f 84 ?? ?? ?? ?? b9 03 00 00 00"), "D_H float");
    uint8_t* eh = (uint8_t*)need(FindUnique("D_EH", "83 f9 05 0f 87 ?? ?? ?? ?? 89 c8 48 8d 0d"), "D_EH");
    if (!ok) return false;

    game::orderVtableType2 = Rel32Target(vt2, 3, 7);
    game::CreateTaskMoreBasic = (decltype(game::CreateTaskMoreBasic))Rel32Target(de, 1, 5);
    g_intelTaskOff = *(int32_t*)(de + 8);
    g_intelTaskSub = *(int32_t*)(de + 15) - g_intelTaskOff;
    game::CreateTaskBasic = (decltype(game::CreateTaskBasic))df;
    game::AreaCheck = (decltype(game::AreaCheck))dh;
    game::areaCheckRadius = (float*)Rel32Target(dhf, 4, 8);
    if (Rel32Target(dhf + 19, 1, 5) != dh) { Log("DispatchCtrl: D_H_f does not call D_H\n"); return false; }
    if (dejcc != (uint8_t*)game::CreateTaskMoreBasic + 0x96) { Log("DispatchCtrl: D_E jcc not at D_E+0x96\n"); return false; }
    // wanted level / score globals inside D_EH: mov [rip+x],0 at +0x1b and mov [rip+x],eax at +0xfc
    if (!BytesAre(eh + 0x1b, "c7 05 ?? ?? ?? ?? 00 00 00 00") || !BytesAre(eh + 0xfc, "89 05")) {
        Log("DispatchCtrl: D_EH layout changed\n"); return false;
    }
    game::wantedLevelGlobal = (int*)Rel32Target(eh + 0x1b, 2, 10);
    game::wantedScoreGlobal = (int*)Rel32Target(eh + 0xfc, 2, 6);

    static const Ins L665[] = { {7, I_PLAIN}, {7, I_PLAIN} };
    static const Ins L562[] = { {7, I_PLAIN}, {7, I_PLAIN} };
    static const Ins L406[] = { {5, I_PLAIN}, {5, I_PLAIN}, {5, I_PLAIN} };
    static const Ins L261[] = { {3, I_PLAIN}, {8, I_PLAIN}, {8, I_PLAIN} };
    static const Ins LFn1[] = { {2, I_PLAIN}, {2, I_PLAIN}, {2, I_PLAIN}, {2, I_PLAIN}, {1, I_PLAIN}, {1, I_PLAIN}, {1, I_PLAIN}, {1, I_PLAIN}, {4, I_PLAIN} };
    static const Ins LFn2[] = { {1, I_PLAIN}, {1, I_PLAIN}, {1, I_PLAIN}, {4, I_PLAIN}, {3, I_PLAIN}, {2, I_PLAIN}, {2, I_PLAIN} };
    static const Ins LEH[] = { {3, I_PLAIN}, {6, I_JCC32}, {2, I_PLAIN}, {7, I_RIPLEA} };

    if (!DetourSite("D_665", d665, L665, countof(L665), (void*)Stub_D665, &g_tramp_D665)) return false;
    if (!DetourSite("D_562", d562, L562, countof(L562), (void*)Stub_D562, &g_tramp_D562)) return false;
    if (!DetourSite("D_406", d406, L406, countof(L406), (void*)Stub_D406, &g_tramp_D406)) return false;
    if (!DetourSite("D_261", d261, L261, countof(L261), (void*)Stub_D261, &g_tramp_D261)) return false;
    g_resume_D240 = d240 + 0x1a;   // mov rax,[rbx] after the ped type write
    if (!WriteJmp14("D_240", d240, 14, (void*)Stub_D240)) return false;
    if (!HookFunction("D_fn1", fn1, LFn1, countof(LFn1), (void*)Hook_Fn1, (void**)&o_Fn1)) return false;
    if (!HookFunction("D_fn2", fn2, LFn2, countof(LFn2), (void*)Hook_Fn2, (void**)&o_Fn2)) return false;
    // Legacy NOPs a jbe here; clang inverted the branch, so the jne becomes an unconditional jmp (same target).
    static const uint8_t jmp[2] = { 0x90, 0xE9 };
    if (!WriteBytes(dejcc, jmp, 2)) return false;
    if (!HookFunction("D_EH", eh, LEH, countof(LEH), (void*)Hook_EH, (void**)&o_EH)) return false;
    return true;
}
