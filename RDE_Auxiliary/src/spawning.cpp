// Spawning: dispatch vehicles on demand and ped groups. Legacy: Init_Spawning 0x1800085A0, CreatePedGroup
// 0x180008790, SpawnDispatchVehicleForPlayerEx 0x180008890.
#include "rde.h"
#include <map>

namespace game {
    void* (*GetLocalPlayerPed)();                                       // S_4
    uint8_t* serviceEntries;                                            // S_1 base
    static void* (*SpawnHeliVehicle)(void* entry, uint32_t* model, uint8_t b);   // S_2 (dispatch type 4)
    static void* (*SpawnBoatVehicle)(void* entry, uint32_t* model);              // S_3 (dispatch type 13)
    static int (*AllocPedGroup)(int type, int b);                                // S_5
    static void (*SetLeader)(void* membership, void* ped);                       // S_6
    static void (*AddFollower)(void* membership, void* ped);                     // S_7
    static void (*ProcessGroup)(void* group);                                    // S_8
    static uint8_t* pedGroups;                                                   // S_9
}

// Ped group array: stride 0xc8, membership at +0x10 (both read off E0x12e66da..E0x12e66ec). The +0xb5 byte the
// original clears is from Legacy and not checked in Enhanced.
constexpr size_t GROUP_SIZE = 0xc8, GROUP_MEMBERSHIP = 0x10, GROUP_FLAG = 0xb5;
// Dispatch type 1 (police automobile) spawns through the service's vtable: slot 0x90 with two fields of the service
// (Legacy dword_1800124D0/D4/D8). The doc records them unchanged at E0x12e41d0.
constexpr int VT_SPAWN = 0x90, SVC_SPAWN_A = 0xc0, SVC_SPAWN_B = 0xc4;

// Legacy lookup 0x620e30, inlined in Enhanced at E0x12e9450: 3 entries of 0x2a0, then 64 of 0xa0 at +0x7e0;
// each keyed by the incident pointer at +0x78.
void* game::FindServiceEntry(void* incident) {
    if (!serviceEntries || !incident) return nullptr;
    for (int i = 0; i < 3; i++) {
        uint8_t* e = serviceEntries + i * 0x2a0;
        if (*(void**)(e + 0x78) == incident) return e;
    }
    for (int i = 0; i < 64; i++) {
        uint8_t* e = serviceEntries + 0x7e0 + i * 0xa0;
        if (*(void**)(e + 0x78) == incident) return e;
    }
    return nullptr;
}

static std::map<uint32_t, uint32_t> g_modelIndex;   // qword_180012500
static SRWLOCK g_modelLock = SRWLOCK_INIT;

uint32_t ModelIndexForHash(uint32_t hash) {          // sub_180003E80
    if (!hash) return 0xFFFFFFFF;
    AcquireSRWLockExclusive(&g_modelLock);
    auto it = g_modelIndex.find(hash);
    uint32_t idx;
    if (it != g_modelIndex.end()) idx = it->second;
    else {
        uint32_t i = 0;
        idx = (game::GetModelInfo && game::GetModelInfo(hash, &i)) ? i : 0xFFFFFFFF;
        g_modelIndex[hash] = idx;
    }
    ReleaseSRWLockExclusive(&g_modelLock);
    return idx;
}

// ---------------------------------------------------------------- exports
RDE_EXPORT bool CreatePedGroup(void** peds, uint32_t count) {
    if (!game::pedGroups || !peds || count - 1 > 7) return false;
    int type = count == 7 ? 7 : (count == 1 ? 1 : (int)count - 1);
    int idx = game::AllocPedGroup(type, 0);
    if (idx == -1) return false;
    uint8_t* g = game::pedGroups + GROUP_SIZE * idx;
    g[GROUP_FLAG] = 0;
    game::SetLeader(g + GROUP_MEMBERSHIP, peds[0]);
    game::ProcessGroup(g);
    for (uint32_t i = 1; i < count; i++) {
        game::AddFollower(g + GROUP_MEMBERSHIP, peds[i]);
        game::ProcessGroup(g);
    }
    return true;
}

RDE_EXPORT int SpawnDispatchVehicleForPlayerEx(uint32_t modelHash, int type) {
    if (!modelHash || !game::SpawnHeliVehicle || !game::serviceEntries) return 0;
    uint32_t idx = ModelIndexForHash(modelHash);
    if (idx == 0xFFFFFFFF) return 0;
    void* inc = game::FindIncidentForPed(1, game::GetLocalPlayerPed ? game::GetLocalPlayerPed() : nullptr);
    if (!inc) return 0;
    void* entry = game::FindServiceEntry(inc);
    if (!entry) return 0;
    void* veh = nullptr;
    {
        TlsSwap tls;
        switch (type) {
        case 4: veh = game::SpawnHeliVehicle(entry, &idx, 0); break;
        case 13: veh = game::SpawnBoatVehicle(entry, &idx); break;
        case 1:
            if (game::dispatchServices && game::dispatchServices[1]) {
                uint8_t* svc = (uint8_t*)game::dispatchServices[1];
                auto fn = *(void* (**)(void*, void*, uint32_t*, void*, void*))(*(uint8_t**)svc + VT_SPAWN);
                veh = fn(svc, entry, &idx, svc + SVC_SPAWN_A, svc + SVC_SPAWN_B);
            }
            break;
        }
    }
    return veh ? GetHandleFromAddress(veh) : 0;
}

RDE_EXPORT int SpawnDispatchVehicleForPlayer(uint32_t modelHash) { return SpawnDispatchVehicleForPlayerEx(modelHash, 4); }

// ---------------------------------------------------------------- init
bool Init_Spawning() {
    bool ok = true;
    auto need = [&](void* p, const char* what) { if (!p) { Log("Spawning: %s not found\n", what); ok = false; } return p; };
    if (uint8_t* p = (uint8_t*)need(FindUnique("S_1", "48 8d 0d ?? ?? ?? ?? 66 66 66 2e 0f 1f 84 00 00 00 00 00 48 39 94 08 58 08 00 00"), "S_1")) {
        game::serviceEntries = Rel32Target(p, 3, 7);
        // the inlined lookup must still have the layout FindServiceEntry assumes: keys at +0x858/+0x8f8/+0x998/+0xa38
        // (= 0x7e0 + k*0xa0 + 0x78), 0x280 per step up to 0x2800
        if (!BytesAre(p + 0x1d, "48 39 94 08 f8 08 00 00 74 ?? 48 39 94 08 98 09 00 00 74 ?? 48 39 94 08 38 0a 00 00 74 ?? "
                                "48 05 80 02 00 00 48 3d 00 28 00 00")) {
            Log("Spawning: S_1 lookup layout changed\n");
            ok = false;
        }
    }
    game::SpawnHeliVehicle = (decltype(game::SpawnHeliVehicle))need(FindUnique("S_2",
        "41 57 41 56 41 55 41 54 56 57 55 53 48 81 ec 88 00 00 00 44 0f 29 44 24 70 0f 29 7c 24 60 0f 29 74 24 50 45 89 c4"), "S_2");
    game::SpawnBoatVehicle = (decltype(game::SpawnBoatVehicle))need(FindUnique("S_3",
        "56 57 53 48 81 ec a0 01 00 00 44 0f 29 bc 24 90 01 00 00 44 0f 29 b4 24 80 01 00 00 44 0f 29 ac 24 70 01 00 00 "
        "44 0f 29 a4 24 60 01 00 00 44 0f 29 9c 24 50 01 00 00 44 0f 29 94 24 40 01 00 00 44 0f 29 8c 24 30 01 00 00 "
        "44 0f 29 84 24 20 01 00 00 0f 29 bc 24 10 01 00 00 0f 29 b4 24 00 01 00 00 48 89 d7"), "S_3");
    if (uint8_t* p = (uint8_t*)need(FindUnique("S_4", "e8 ?? ?? ?? ?? 48 85 c0 74 ?? 48 8b 80 a8 10 00 00 48 8d 88 30 08 00 00 48 85 c0 48 0f 44 c8 8b 89 b8 00 00 00"), "S_4"))
        game::GetLocalPlayerPed = (void* (*)())Rel32Target(p, 1, 5);
    game::AllocPedGroup = (decltype(game::AllocPedGroup))need(FindUnique("S_5",
        "41 57 41 56 41 55 41 54 56 57 55 53 48 83 ec 28 49 89 d6 41 89 cc"), "S_5");
    game::SetLeader = (decltype(game::SetLeader))need(FindUnique("S_6",
        "56 57 55 53 48 83 ec 28 48 89 d6 48 89 cf 48 85 d2 74 ??"), "S_6");
    game::AddFollower = (decltype(game::AddFollower))need(FindUnique("S_7", "48 83 ec 28 48 85 d2 74 ?? 48 39 51 10"), "S_7");
    game::ProcessGroup = (decltype(game::ProcessGroup))need(FindUnique("S_8",
        "56 57 48 83 ec 28 48 89 ce 48 8d 79 10 48 89 f9 e8 ?? ?? ?? ?? 48 83 be 90 00 00 00 00"), "S_8");
    if (uint8_t* p = (uint8_t*)need(FindUnique("S_9", "48 8d 3d ?? ?? ?? ?? 49 8d 34 3c"), "S_9")) {
        game::pedGroups = Rel32Target(p, 3, 7);
        // the same code computes the group address: imul r12,rax,0xc8 just before the lea
        if (!BytesAre(p - 7, "4c 69 e0 c8 00 00 00")) { Log("Spawning: ped group stride changed\n"); ok = false; }
    }
    return ok;
}
