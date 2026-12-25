// Standalone Script Hook V script. Uses only player, network, screen and timer getters.
// No RDE initialization, entity changes, save access or input simulation.
#include <windows.h>
#include <cstdio>
#include <cstdint>

// Names in the official x64 ScriptHookV import library use the MSVC ABI.
extern "C" {
void scriptRegister(HMODULE, void(*)()) asm("?scriptRegister@@YAXPEAUHINSTANCE__@@P6AXXZ@Z");
void scriptUnregister(HMODULE) asm("?scriptUnregister@@YAXPEAUHINSTANCE__@@@Z");
void scriptWait(DWORD) asm("?scriptWait@@YAXK@Z");
void nativeInit(uint64_t) asm("?nativeInit@@YAX_K@Z");
void nativePush64(uint64_t) asm("?nativePush64@@YAX_K@Z");
uint64_t* nativeCall() asm("?nativeCall@@YAPEA_KXZ");
}
static unsigned readValue(uint64_t id, int arg=-1) {
    nativeInit(id);
    if (arg>=0) nativePush64(arg);
    const auto result=nativeCall();
    return result ? (unsigned)*result : 0;
}
static void run() {
    int ready=0;
    for (int i=0; i<240; ++i) {
        scriptWait(1000);
        const unsigned session=readValue(0xD83C2B94E7508980ULL);
        if (session) return;
        const unsigned id=readValue(0x4F8644AF03D0E0D6ULL);
        const unsigned active=id<32 ? readValue(0x5E9564D8246B909AULL,(int)id) : 0;
        const unsigned visible=readValue(0x5A859503B0C08678ULL);
        const unsigned timer=readValue(0x9CD27B0045628463ULL);
        ready=active && visible ? ready+1 : 0;
        if (FILE* f=fopen("StoryCheck.log","a")) {
            fprintf(f,"tick=%d timer=%u session=%u playing=%u visible=%u consecutive=%d\n",
                    i,timer,session,active,visible,ready);
            fclose(f);
        }
        if (ready>=10) break;
    }
    for (;;) scriptWait(10000);
}
BOOL WINAPI DllMain(HMODULE self, DWORD reason, LPVOID) {
    if (reason==DLL_PROCESS_ATTACH) scriptRegister(self, run);
    if (reason==DLL_PROCESS_DETACH) scriptUnregister(self);
    return TRUE;
}
