// Compile production code into a test host. No generated instructions are executed.
#include "rde.h"
#include <cstdio>
#include <cstring>
#include <cassert>

static void* reject;
static bool TestProtect(void* p, size_t, DWORD, DWORD* old) {
    *old = 0;
    return p != reject;
}
#define VirtualProtect TestProtect
#include "core.cpp"
#undef VirtualProtect
#include "main.cpp"
#include "native_table_tests.h"
#include "dispatch_data.h"

static int calls, failAt, effects, installs, removes;
static bool installOK, removeOK, dispatchOK;
static uint8_t scratch[256];
static void* original;
static bool step() {
    ++calls;
    if (calls == failAt) return false;
    static const uint8_t value[2] = {17,19};
    return StageBytes(scratch+calls*4, value, 2);
}
bool Init_Spotlights() { return step(); }
bool Init_DispatchCtrl() { return step(); }
bool Init_BlipCtrl() { return step(); }
bool Init_NativeAddr() { return step(); }
bool Init_Spawning() { return step(); }
bool Init_NativeHooks() { return step(); }
bool Init_VehicleSets() { return step(); }
void Spotlights_Connect(bool enabled) { effects += enabled ? 1 : -1; }
void Dispatch_Connect() { ++effects; }
bool Dispatch_Disconnect() { --effects; return dispatchOK; }
void Blip_Connect() { ++effects; }
void Blip_Disconnect() { --effects; }
bool NativeHooks_Install() { ++installs; return installOK; }
bool NativeHooks_Uninstall() { ++removes; return removeOK; }
static void reset() {
    memset(scratch, 0x50, sizeof scratch);
    g_game.exec[0] = {scratch, scratch+sizeof scratch};
    g_game.nexec = 1;
    reject = original = nullptr;
    state = State::Cold;
    g_saved.clear();
    calls = failAt = effects = installs = removes = 0;
    installOK = removeOK = dispatchOK = true;
}
static bool untouched() {
    for (auto x : scratch) if (x != 0x50) return false;
    return true;
}
static bool install() { return HookFunctionAuto("fixture", scratch, scratch+144, &original); }
int main() {
    reset();
    table_test::Run(scratch);
    RoadblockData road{};
    assert(road.ValidCounts());
    road.pedCount = road.vehicleCount = 4;
    road.propCount = 5;
    assert(road.ValidCounts());
    for (auto* field : {&road.pedCount, &road.vehicleCount, &road.propCount}) {
        const uint8_t limit = *field;
        for (int count = limit + 1; count <= 255; ++count) {
            *field = uint8_t(count);
            assert(!road.ValidCounts());
        }
        *field = limit;
    }
    puts("PASS roadblock_counts_all_oversized_bytes");
    Ins ins{};
    uint8_t mov[] = {0x66,0xb8,0x34,0x12};
    uint8_t other[] = {0x66,0xc7,0xc0,2,0};
    uint8_t rex[] = {0x66,0x48,0xb8,1,2,3,4,5,6,7,8};
    assert(DecodeOne(mov,&ins) && ins.len==sizeof mov);
    assert(DecodeOne(other,&ins) && ins.len==sizeof other);
    assert(DecodeOne(rex,&ins) && ins.len==sizeof rex);
    puts("PASS operand_size_override");

    scratch[0]=0xe9;
    int32_t offset=27;
    memcpy(scratch+1,&offset,4);
    assert(install() && original && scratch[32]!=0x50 && scratch[0]==0xe9);
    assert(UnhookFunction(scratch) && scratch[32]==0x50 && g_saved.empty());
    puts("PASS thunk_restore_address");
    original=nullptr;
    offset=-5;
    memcpy(scratch+1,&offset,4);
    assert(!install() && !original && g_saved.empty());
    puts("PASS cyclic_forwarder_refused");

    reset();
    assert(install() && original);
    reject=scratch;
    assert(!UnhookFunction(scratch) && g_saved.size()==1 && scratch[0]!=0x50);
    reject=nullptr;
    assert(UnhookFunction(scratch) && untouched() && g_saved.empty());
    puts("PASS restore_failure_loses_record");

    reset();
    reject=scratch;
    assert(!install() && !original && g_saved.empty() && untouched());
    puts("PASS install_failure_publishes_original");
    reset();
    void* continuation = nullptr;
    void* neverApplied = nullptr;
    {
        PatchBatch batch;
        assert(install() && original && untouched());
        continuation = original;
        assert(HookFunctionAuto("second", scratch+80, scratch+144, &neverApplied));
        assert(neverApplied);
        reject=scratch+80;
        assert(!batch.Commit());
    }
    // Model the late pointer read by a stub returning after rollback.
    if (original != continuation || neverApplied || !g_saved.empty() || !untouched()) {
        puts("FAIL partial_batch_continuation_lifetime");
        return 1;
    }
    puts("PASS partial_batch_continuation_lifetime");
    reset();
    {
        PatchBatch batch;
        assert(install() && original);
        continuation = original;
        assert(batch.Commit());
    }
    reject = scratch;
    assert(!RestoreStartupSites() && original == continuation && g_saved.size() == 1);
    reject = nullptr;
    assert(RestoreStartupSites() && original == continuation && untouched());
    puts("PASS startup_restore_retry_keeps_continuation");
    reset();
    {
        PatchBatch batch;
        assert(install() && !StageBytes(scratch+4,mov,sizeof mov));
    }
    assert(!original && g_saved.empty() && untouched());
    puts("PASS overlapping_sites_rejected");

    for (int at=1;at<=7;at++) {
        reset(); failAt=at;
        assert(!RdeInitAll() && calls==at && g_saved.empty() && untouched());
        assert(ConnectSSR()<0 && !installs && !effects);
    }
    puts("PASS init_continues_after_failure (all seven stages)");
    reset(); reject=scratch+16;
    assert(!RdeInitAll() && g_saved.empty() && untouched() && ConnectSSR()<0);
    puts("PASS init_write_failure_rolls_back");
    reset(); installOK=false;
    assert(RdeInitAll() && ConnectSSR()<0 && !effects && installs==1 && state==State::Failed);
    assert(ConnectSSR()<0 && installs==1 && untouched() && g_saved.empty());
    puts("PASS connected_despite_hook_failure");
    reset();
    assert(RdeInitAll() && ConnectSSR()==0);
    assert(DisconnectSSRChecked(-1)==0);
    assert(DisconnectSSRChecked(-1)<0 && removes==1);
    assert(untouched() && g_saved.empty() && !effects && ConnectSSR()<0);
    puts("PASS managed_activation_cancelled");
    reset();
    assert(RdeInitAll() && calls==7 && ConnectSSR()==0 && ConnectSSR()==0 && installs==1 && effects==3);
    DisconnectSSR(0);
    assert(DisconnectSSRChecked(0)==0);
    assert(!effects && removes==1 && ConnectSSR()==0 && effects==3 && installs==2);
    puts("PASS connect_disconnect_reconnect");
    removeOK=false;
    assert(DisconnectSSRChecked(0)<0);
    assert(state==State::Failed && ConnectSSR()<0 && !effects && removes==2);
    puts("PASS incomplete_hook_cleanup_blocks_reconnect");

    reset();
    assert(DisconnectSSRChecked(0)==0 && state==State::Cold && !removes);
    assert(RdeInitAll() && ConnectSSR()==0);
    dispatchOK=false;
    assert(DisconnectSSRChecked(-1)<0 && state==State::Failed && removes==1 && !effects);
    assert(!g_saved.empty() && ConnectSSR()<0);
    puts("PASS failed_dispatch_cleanup_still_attempts_hook_cleanup");

    reset();
    assert(RdeInitAll() && ConnectSSR()==0);
    reject=scratch+4;
    assert(DisconnectSSRChecked(-1)<0 && state==State::Failed && removes==1 && !effects);
    assert(g_saved.size()==1 && g_saved[0].at==scratch+4 && ConnectSSR()<0);
    puts("PASS incomplete_startup_restoration_preserves_record");
    return 0;
}
