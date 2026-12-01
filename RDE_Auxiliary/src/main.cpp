// DllMain, the init sequence and ConnectSSR / DisconnectSSR. Legacy: DllMain 0x1800053F0, ConnectSSR 0x180005390,
// DisconnectSSR 0x1800053C0. The original first loaded EasyHook64.dll / EasyHookPatch.dll and MinHook; this port
// has its own hook layer (core.cpp), so the EasyHook DLLs are no longer needed.
#include "rde.h"

static bool g_ssrConnected;   // byte_180012560

// Same order and log lines as the original rdeaux.log.
bool RdeInitAll() {
    LogOpen(true);
    bool all = true;
    auto step = [&](const char* name, bool ok) { Log("%s: %s\n", name, ok ? "success" : "FAILURE"); all &= ok; };
    step("Spotlights", Init_Spotlights());
    step("DispatchCtrl", Init_DispatchCtrl());
    step("BlipCtrl", Init_BlipCtrl());
    step("NativeAddr", Init_NativeAddr());
    step("Spawning", Init_Spawning());
    step("NativeHooks", Init_NativeHooks());
    step("VehicleSets", Init_VehicleSets());   // new line, Enhanced only
    LogClose();
    return all;
}

RDE_EXPORT int64_t ConnectSSR() {
    g_ssrConnected = true;
    Spotlights_Connect(true);
    Dispatch_Connect();
    Blip_Connect();
    NativeHooks_Install();
    return 0;
}

RDE_EXPORT void DisconnectSSR(int64_t) {
    g_ssrConnected = false;
    Spotlights_Connect(false);
    Dispatch_Disconnect();
    Blip_Disconnect();
    NativeHooks_Uninstall();
}

BOOL WINAPI DllMain(HINSTANCE, DWORD reason, LPVOID) {
    if (reason == DLL_PROCESS_ATTACH) {
        if (GameImageInit((uint8_t*)GetModuleHandleW(nullptr))) RdeInitAll();
    }
    return TRUE;
}
