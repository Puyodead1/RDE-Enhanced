// RDE_Auxiliary for GTA V Enhanced: shared declarations.
// Rewritten from the IDA decompile of RDE_Auxiliary.asi 4.1.5 (Legacy). Unofficial port, see README.md.
#pragma once
#include <windows.h>
#include <stdint.h>
#include <stddef.h>

#define RDE_EXPORT extern "C" __declspec(dllexport)

// ---------------------------------------------------------------- log (rdeaux.log, same lines as the original)
void Log(const char* fmt, ...);
void LogOpen(bool truncate);
void LogClose();

// ---------------------------------------------------------------- game image + patterns (core.cpp)
struct GameImage {
    uint8_t* base = nullptr;   // module base (or the loaded dump in the offline test)
    size_t size = 0;
    struct Range { uint8_t* lo; uint8_t* hi; } exec[16];
    int nexec = 0;
    bool Contains(const void* p) const { return (uint8_t*)p >= base && (uint8_t*)p < base + size; }
    bool InExec(const void* p) const {
        for (int i = 0; i < nexec; i++) if ((uint8_t*)p >= exec[i].lo && (uint8_t*)p < exec[i].hi) return true;
        return false;
    }
};
extern GameImage g_game;
extern bool g_dryRun;          // offline test: resolve and build, never write game memory

bool GameImageInit(uint8_t* base);
// Finds `pat` ("48 8b ?? ..") in the executable sections; requires exactly one hit, logs the count otherwise.
uint8_t* FindUnique(const char* id, const char* pat, int offset = 0);
uint8_t* Rel32Target(uint8_t* insn, int dispOffset, int insnLen);   // rip/branch target of an instruction
bool BytesAre(const uint8_t* p, const char* pat);                    // same syntax as FindUnique

// ---------------------------------------------------------------- code patching (core.cpp)
enum InsKind : uint8_t {
    I_PLAIN,      // copied as is (no rip-relative operand, no branch)
    I_JCC8,       // 7x rel8
    I_JMP8,       // eb rel8
    I_JCC32,      // 0f 8x rel32
    I_JMP32,      // e9 rel32
    I_CALL32,     // e8 rel32
    I_RIPLEA,     // [rex] 8d modrm(00 reg 101) disp32  -> mov reg, imm64
};
struct Ins { uint8_t len; uint8_t kind; };

// Copies the instructions `ins` from `src` into executable memory, rewriting the relative ones so they work
// anywhere, and ends with an absolute jmp to src + total length. Returns the copy, or null.
uint8_t* BuildTrampoline(const char* id, uint8_t* src, const Ins* ins, int nins, int* windowOut = nullptr);
// Writes a 14-byte absolute jmp to `to` at `at`, fills the rest of the window [at, at+window) with int3.
bool WriteJmp14(const char* id, uint8_t* at, int window, void* to);
bool WriteBytes(void* at, const void* bytes, size_t n);
// Used only by the serialized initialization and connect paths. Queue all sites
// until validation succeeds. This does not synchronize executing game threads.
class PatchBatch {
    size_t mark;
    bool open = true;
public:
    PatchBatch();
    ~PatchBatch();
    PatchBatch(const PatchBatch&) = delete;
    PatchBatch& operator=(const PatchBatch&) = delete;
    bool Commit();
};
bool StageBytes(uint8_t* at, const void* bytes, size_t n);
void RestoreStartupSites();
// Function hook: trampoline (the original) + jmp at the entry. *orig receives the callable original.
bool HookFunction(const char* id, uint8_t* fn, const Ins* ins, int nins, void* detour, void** orig);
// Mid-function detour into an asm stub. *tramp receives the relocated copy (the stub's exit).
bool DetourSite(const char* id, uint8_t* site, const Ins* ins, int nins, void* stub, void** tramp);

// Function hook on an entry whose layout is not known in advance (native handlers): decodes the prologue with a
// small table of the usual prologue instructions and fails on anything else.
bool HookFunctionAuto(const char* id, uint8_t* fn, void* detour, void** orig);
bool UnhookFunction(uint8_t* fn);   // restores the bytes under a jmp14 written by HookFunction/WriteJmp14

template <size_t N> constexpr int countof(const Ins (&)[N]) { return (int)N; }

// ---------------------------------------------------------------- main-thread TLS (natives.cpp)
extern uint64_t g_mainTls;     // gs:[0x58] of the game's main thread (captured in the blip UI tick)
struct TlsSwap {               // run game code with the main thread's TLS, like the original
    uint64_t saved;
    TlsSwap();
    ~TlsSwap();
};

// ---------------------------------------------------------------- game functions shared between modules
namespace game {
    // N_*
    extern int  (*GetScriptGuid)(void* entity);                 // N_2  E0x149200
    extern void (*ResetDefaultMotivation)(void* intel);         // N_3  E0xd666b0 (Legacy g_fn_reset_dm)
    extern void* (*GetModelInfo)(uint32_t hash, uint32_t* idx); // N_4  E0xfe9be0
    extern bool (*IsModelIndexValid)(uint32_t* idx);            // N_5  E0x12b7ab0
    extern void (*SetIntelHash)(void* intel, uint32_t h);       // N_6  E0xd637d0 (Legacy g_fn_set_hash)
    extern void* (*GetActiveThread)();                          // N_7  E0x91dbd0
    extern uint8_t** commandBuckets;                            // N_1  E0x3ed4c20 (s_CommandHash.m_Buckets, bss)
    // S_*
    extern void* (*GetLocalPlayerPed)();                        // S_4  E0xd3cc30
    extern uint8_t* serviceEntries;                             // S_1  E0x4718010 (lookup is inlined)
    void* FindServiceEntry(void* incident);                     // the inlined Legacy 0x620e30
    // D_*
    extern void** dispatchServices;                             // D_list E0x4717e90
    void* FindIncidentForPed(int service, void* ped);           // Legacy sub_180003E20
}
uint32_t ModelIndexForHash(uint32_t hash);                      // cached N_4 (Legacy sub_180003E80)

// Ped type field (bits 14..20) and intelligence pointer, unchanged in Enhanced (checked at E0x12f3926/E0x15157e0).
constexpr int OFF_PEDTYPE = 0x1098;
constexpr int OFF_INTEL = 0x10a0;
constexpr uint32_t PEDTYPE_MASK = 0x1FC000;
inline uint32_t& PedTypeField(void* ped) { return *(uint32_t*)((uint8_t*)ped + OFF_PEDTYPE); }
inline void* PedIntel(void* ped) { return *(void**)((uint8_t*)ped + OFF_INTEL); }

// ---------------------------------------------------------------- module init / connect
bool RdeInitAll();   // main.cpp: every Init_* with the original rdeaux.log lines
bool Init_Spotlights();
bool Init_DispatchCtrl();
bool Init_BlipCtrl();
bool Init_NativeAddr();
bool Init_Spawning();
bool Init_NativeHooks();
bool Init_VehicleSets();   // vehsets.cpp: not in the original (Enhanced inlines the vehicle-set getter)

void Spotlights_Connect(bool on);
void Dispatch_Connect();
bool Dispatch_Disconnect();
void Blip_Connect();
void Blip_Disconnect();
bool NativeHooks_Install();
bool NativeHooks_Uninstall();

RDE_EXPORT int GetHandleFromAddress(void* entity);
RDE_EXPORT void CreateMoreBasicManagerTaskForPed(void* ped);
extern "C" void OncePerUiTick();   // stubs_enh.asm, exported with /EXPORT (build.ps1)
