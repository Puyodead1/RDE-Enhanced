// Vehicle-set lookups: make every dispatch vehicle-set lookup go through the out-of-line getter again.
// Not in the original ASI: Legacy called the getter (0x620308) from all its dispatch callers, so SixStarResponse's
// EasyHook hook on it (VehicleSetController.cs) saw every lookup. Enhanced (clang) copied the getter's loop into six
// places; only two calls to E0x12d72c0 are left. Each copy here gets a detour into a stub (stubs_enh.asm, Stub_VS_*)
// that calls the getter with the copy's hash register:
//   - found: put the result where the copy keeps its variant (base + offset registers), redo the copy's own register
//     loads, and continue at the copy's found label;
//   - not found: redo the copy's register loads and continue at its loop, so the game's own search runs unchanged.
// The loop index/count registers the copies use were checked to be dead after each found label.
#include "rde.h"

extern "C" {
    // shared by all stubs
    void* g_vs_getter;     // E0x12d72c0, the getter (hash in ecx -> 0x50-byte variant or 0)
    void* g_vs_pNet;       // E0x43528bc, dword: current net game type, compared with variant +0
    void* g_vs_pByte;      // E0x29cb211, byte: second accepted value of variant +4
    void* g_vs_pArr;       // E0x4716f70, qword: the vehicle-set array (stride 0x18; count word at E0x4716f78)
    // per site: loop (the copy's search loop, not-found exit) and found label
    void* g_vsA_loop;  void* g_vsA_found;
    void* g_vsB1_loop; void* g_vsB1_found;
    void* g_vsB2_loop; void* g_vsB2_found;
    void* g_vsB3_loop; void* g_vsB3_found;
    void* g_vsC_loop;  void* g_vsC_found;
    void* g_vsD_loop;  void* g_vsD_found;
    void Stub_VS_A(); void Stub_VS_B1(); void Stub_VS_B2(); void Stub_VS_B3(); void Stub_VS_C(); void Stub_VS_D();
}

struct VsSite {
    const char* id;
    const char* pat;     // hits the window (the copy's three loads + xor + jmp short to the loop)
    int len1;            // length of the first load (6 for "8b 15/05", 7 with a REX prefix)
    int found;           // found label, relative to the window
    const char* foundBytes;
    void* stub;
    void** loop;
    void** foundOut;
};

// Window: <load dword net> <movzx byte> <mov qword array> <xor idx,idx> <jmp short loop>. Followed by alignment nops
// and the loop's "inc idx" (the loop's continue target), so nothing jumps into the window.
static const VsSite kSites[] = {
    // E0x12e27a0: hash r8d; variant rsi+rdi at E0x12e28a1
    { "VS_A",  "8b 15 ?? ?? ?? ?? 0f b6 2d ?? ?? ?? ?? 4c 8b 15 ?? ?? ?? ?? 31 c9 eb 12 66 0f 1f 44 00 00 48 ff c1 4c 39 c9",
      6, 0x7f, "0f b7 5c 3e 18 66 85 db", (void*)Stub_VS_A, &g_vsA_loop, &g_vsA_found },
    // E0x12e2a60, first copy: hash r9d; variant rbx+r14 at E0x12e2b93
    { "VS_B1", "8b 05 ?? ?? ?? ?? 0f b6 3d ?? ?? ?? ?? 48 8b 35 ?? ?? ?? ?? 31 ed eb 14",
      6, 0x87, "66 42 83 7c 33 18 00", (void*)Stub_VS_B1, &g_vsB1_loop, &g_vsB1_found },
    // E0x12e2a60, second copy: hash r8d; variant r15+r13 at E0x12e2d13
    { "VS_B2", "8b 15 ?? ?? ?? ?? 0f b6 1d ?? ?? ?? ?? 48 8b 35 ?? ?? ?? ?? 31 ff eb 08",
      6, 0x6b, "43 80 7c 2f 08 00", (void*)Stub_VS_B2, &g_vsB2_loop, &g_vsB2_found },
    // E0x12e2a60, third copy: hash r8d; variant rbx at E0x12e2f7f
    { "VS_B3", "8b 15 ?? ?? ?? ?? 0f b6 2d ?? ?? ?? ?? 48 8b 35 ?? ?? ?? ?? 31 ff eb 14",
      6, 0x73, "41 8b 84 24 a4 00 00 00", (void*)Stub_VS_B3, &g_vsB3_loop, &g_vsB3_found },
    // E0x12e9ae0: hash r8d; variant r13-rbx at E0x12e9be7 (rcx = variant+4 there)
    { "VS_C",  "44 8b 1d ?? ?? ?? ?? 0f b6 3d ?? ?? ?? ?? 4c 8b 15 ?? ?? ?? ?? 31 f6 eb 12",
      7, 0x86, "49 29 dd 49 8d 55 10", (void*)Stub_VS_C, &g_vsC_loop, &g_vsC_found },
    // E0x12ebfe0: hash r8d; variant rsi+rdi at E0x12ec0f1
    { "VS_D",  "8b 15 ?? ?? ?? ?? 0f b6 2d ?? ?? ?? ?? 4c 8b 15 ?? ?? ?? ?? 31 c9 eb 1a",
      6, 0x87, "0f b7 5c 3e 18 85 db", (void*)Stub_VS_D, &g_vsD_loop, &g_vsD_found },
};

bool Init_VehicleSets() {
    // push rsi; push rdi; movzx r8d,[count]; test; je; mov r9d,[net]; movzx r11d,[byte]; mov r10,[array]
    uint8_t* g = FindUnique("VS_get", "56 57 44 0f b7 05 ?? ?? ?? ?? 4d 85 c0 74 ?? 44 8b 0d ?? ?? ?? ?? 44 0f b6 1d "
                                      "?? ?? ?? ?? 4c 8b 15 ?? ?? ?? ?? 31 d2");
    if (!g) return false;
    g_vs_getter = g;
    g_vs_pNet = Rel32Target(g + 0x0f, 3, 7);
    g_vs_pByte = Rel32Target(g + 0x16, 4, 8);
    g_vs_pArr = Rel32Target(g + 0x1e, 3, 7);

    // Resolve and check every site before patching any.
    constexpr int n = (int)(sizeof kSites / sizeof kSites[0]);
    uint8_t* at[n] = {};
    for (int i = 0; i < n; i++) {
        const VsSite& s = kSites[i];
        uint8_t* w = FindUnique(s.id, s.pat);
        if (!w) return false;
        uint8_t* jmp = w + s.len1 + 16;   // after the two 7-byte loads and the 2-byte xor
        if (Rel32Target(w, s.len1 - 4, s.len1) != g_vs_pNet || Rel32Target(w + s.len1, 3, 7) != g_vs_pByte ||
            Rel32Target(w + s.len1 + 7, 3, 7) != g_vs_pArr || jmp[0] != 0xEB) {
            Log("%s: window does not load the getter's globals\n", s.id);
            return false;
        }
        if (!BytesAre(w + s.found, s.foundBytes)) {
            Log("%s: found label not where expected\n", s.id);
            return false;
        }
        *s.loop = jmp + 2 + (int8_t)jmp[1];
        *s.foundOut = w + s.found;
        at[i] = w;
    }
    for (int i = 0; i < n; i++) {
        const VsSite& s = kSites[i];
        if (!WriteJmp14(s.id, at[i], s.len1 + 18, s.stub)) return false;
    }
    return true;
}
