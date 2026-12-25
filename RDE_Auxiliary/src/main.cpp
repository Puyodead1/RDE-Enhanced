// Load inertly. The managed client must validate its dependencies before InitializeSSR.
#include "rde.h"
#include <mutex>

namespace {
std::mutex lifecycle;
enum class State { Cold, Ready, Connected, Failed };
State state = State::Cold;
}

bool RdeInitAll() {
    if (state != State::Cold) return state == State::Ready || state == State::Connected;
    LogOpen(true);
    const struct { const char* name; bool (*init)(); } modules[] = {
        {"Spotlights", Init_Spotlights}, {"DispatchCtrl", Init_DispatchCtrl},
        {"BlipCtrl", Init_BlipCtrl}, {"NativeAddr", Init_NativeAddr},
        {"Spawning", Init_Spawning}, {"NativeHooks", Init_NativeHooks},
        {"VehicleSets", Init_VehicleSets}
    };
    bool ok = true;
    PatchBatch batch;
    for (const auto& module : modules) {
        bool result = module.init();
        Log("%s: %s\n", module.name, result ? "success" : "FAILURE");
        if (!result) {
            ok = false;
            if (!g_dryRun) break;
        }
    }
    if (ok && !g_dryRun) ok = batch.Commit();
    state = ok && !g_dryRun ? State::Ready : State::Failed;
    LogClose();
    return ok;
}

// Zero means success. A failed or offline initialization can never authorize ConnectSSR.
RDE_EXPORT int InitializeSSR() {
    std::lock_guard<std::mutex> guard(lifecycle);
    if (state == State::Cold) {
        if (!GameImageInit((uint8_t*)GetModuleHandleW(nullptr))) state = State::Failed;
        else RdeInitAll();
    }
    return state == State::Ready || state == State::Connected ? 0 : -1;
}

RDE_EXPORT int64_t ConnectSSR() {
    std::lock_guard<std::mutex> guard(lifecycle);
    if (state == State::Connected) return 0;
    if (state != State::Ready || g_dryRun) return -1;
    if (!NativeHooks_Install()) {
        RestoreStartupSites();
        Log("ConnectSSR: native setup failed, restart required\n");
        state = State::Failed;
        return -2;
    }
    Spotlights_Connect(true);
    Dispatch_Connect();
    Blip_Connect();
    state = State::Connected;
    return 0;
}

RDE_EXPORT int DisconnectSSRChecked(int64_t token) {
    std::lock_guard<std::mutex> guard(lifecycle);
    if (state == State::Failed) return -1;
    if (state != State::Connected) return 0;

    Spotlights_Connect(false);
    const bool dispatchOk = Dispatch_Disconnect();
    Blip_Disconnect();
    const bool hooksOk = NativeHooks_Uninstall();
    if (!dispatchOk || !hooksOk) {
        state = State::Failed;
        Log("DisconnectSSR: incomplete cleanup, restart required\n");
        return -1;
    }
    if (token < 0) {
        state = State::Failed;
        const bool restored = RestoreStartupSites();
        Log("SSR activation or cleanup cancelled, restart required\n");
        return restored ? 0 : -1;
    }
    state = State::Ready;
    return 0;
}

RDE_EXPORT void DisconnectSSR(int64_t token) {
    DisconnectSSRChecked(token);
}
