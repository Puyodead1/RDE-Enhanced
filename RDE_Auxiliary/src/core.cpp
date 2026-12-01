// Pattern scanning, relocating trampolines and code writes.
// Replaces the original's MinHook + EasyHook + InlineDetour: every patch site has a hand-checked instruction
// layout (Ins[]), so no length disassembler is needed. The layouts were checked against a disassembly of the
// Enhanced executable; sitetest prints them (LAYOUT lines) for that purpose.
#include "rde.h"
#include <stdio.h>
#include <stdarg.h>
#include <string.h>
#include <vector>

GameImage g_game;
bool g_dryRun = false;

// ---------------------------------------------------------------- log
static FILE* g_log;
static CRITICAL_SECTION g_logLock;
static bool g_logLockInit;

void LogOpen(bool truncate) {
    if (!g_logLockInit) { InitializeCriticalSection(&g_logLock); g_logLockInit = true; }
    if (!g_log) fopen_s(&g_log, "rdeaux.log", truncate ? "w" : "a");
}
void LogClose() { if (g_log) { fclose(g_log); g_log = nullptr; } }
void Log(const char* fmt, ...) {
    if (!g_logLockInit) { InitializeCriticalSection(&g_logLock); g_logLockInit = true; }
    EnterCriticalSection(&g_logLock);
    bool opened = false;
    if (!g_log) { fopen_s(&g_log, "rdeaux.log", "a"); opened = true; }
    va_list va;
    va_start(va, fmt);
    if (g_log) { vfprintf(g_log, fmt, va); fflush(g_log); }
    if (g_dryRun) { va_list vb; va_start(vb, fmt); vprintf(fmt, vb); va_end(vb); }
    va_end(va);
    if (opened) LogClose();
    LeaveCriticalSection(&g_logLock);
}

// ---------------------------------------------------------------- image
bool GameImageInit(uint8_t* base) {
    auto dos = (IMAGE_DOS_HEADER*)base;
    if (dos->e_magic != IMAGE_DOS_SIGNATURE) return false;
    auto nt = (IMAGE_NT_HEADERS64*)(base + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE) return false;
    g_game.base = base;
    g_game.size = nt->OptionalHeader.SizeOfImage;
    g_game.nexec = 0;
    auto sec = IMAGE_FIRST_SECTION(nt);
    for (int i = 0; i < nt->FileHeader.NumberOfSections && g_game.nexec < 16; i++, sec++) {
        if (!(sec->Characteristics & IMAGE_SCN_MEM_EXECUTE)) continue;
        uint32_t vs = sec->Misc.VirtualSize ? sec->Misc.VirtualSize : sec->SizeOfRawData;
        g_game.exec[g_game.nexec++] = { base + sec->VirtualAddress, base + sec->VirtualAddress + vs };
    }
    return g_game.nexec > 0;
}

struct PatByte { uint8_t v; bool any; };
static bool ParsePattern(const char* pat, std::vector<PatByte>& out) {
    out.clear();
    for (const char* p = pat; *p;) {
        if (*p == ' ') { p++; continue; }
        if (p[0] == '?') { out.push_back({ 0, true }); p += (p[1] == '?') ? 2 : 1; continue; }
        auto hex = [](char c) -> int {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        };
        int hi = hex(p[0]), lo = p[1] ? hex(p[1]) : -1;
        if (hi < 0 || lo < 0) return false;
        out.push_back({ (uint8_t)(hi * 16 + lo), false });
        p += 2;
    }
    return !out.empty();
}

bool BytesAre(const uint8_t* p, const char* pat) {
    std::vector<PatByte> v;
    if (!ParsePattern(pat, v)) return false;
    for (size_t i = 0; i < v.size(); i++) if (!v[i].any && p[i] != v[i].v) return false;
    return true;
}

uint8_t* FindUnique(const char* id, const char* pat, int offset) {
    std::vector<PatByte> v;
    if (!ParsePattern(pat, v)) { Log("%s: bad pattern\n", id); return nullptr; }
    // first non-wildcard byte as the scan anchor
    size_t a = 0;
    while (a < v.size() && v[a].any) a++;
    uint8_t* hit = nullptr;
    int count = 0;
    for (int r = 0; r < g_game.nexec; r++) {
        uint8_t* lo = g_game.exec[r].lo;
        uint8_t* hi = g_game.exec[r].hi - v.size();
        for (uint8_t* p = lo; p <= hi; p++) {
            p = (uint8_t*)memchr(p + a, v[a].v, (size_t)(hi - p) + 1);
            if (!p) break;
            p -= a;
            size_t i = 0;
            for (; i < v.size(); i++) if (!v[i].any && p[i] != v[i].v) break;
            if (i == v.size()) { if (!count) hit = p; count++; }
        }
    }
    if (count != 1) {
        Log("%s: pattern hits %d (need 1)\n", id, count);
        return nullptr;
    }
    if (g_dryRun) Log("  %-10s rva %#llx\n", id, (unsigned long long)(hit + offset - g_game.base));
    return hit + offset;
}

uint8_t* Rel32Target(uint8_t* insn, int dispOffset, int insnLen) {
    return insn + insnLen + *(int32_t*)(insn + dispOffset);
}

// ---------------------------------------------------------------- executable pool
static uint8_t* g_pool;
static size_t g_poolUsed, g_poolSize;

static uint8_t* PoolAlloc(size_t n) {
    n = (n + 15) & ~(size_t)15;
    if (!g_pool) {
        g_poolSize = 0x10000;
        g_pool = (uint8_t*)VirtualAlloc(nullptr, g_poolSize, MEM_COMMIT | MEM_RESERVE, PAGE_EXECUTE_READWRITE);
        if (!g_pool) return nullptr;
        memset(g_pool, 0xCC, g_poolSize);
    }
    if (g_poolUsed + n > g_poolSize) return nullptr;
    uint8_t* p = g_pool + g_poolUsed;
    g_poolUsed += n;
    return p;
}

static void EmitJmp14(std::vector<uint8_t>& o, const void* to) {
    const uint8_t j[6] = { 0xFF, 0x25, 0, 0, 0, 0 };
    o.insert(o.end(), j, j + 6);
    uint64_t a = (uint64_t)to;
    o.insert(o.end(), (uint8_t*)&a, (uint8_t*)&a + 8);
}

uint8_t* BuildTrampoline(const char* id, uint8_t* src, const Ins* ins, int nins, int* windowOut) {
    std::vector<uint8_t> o;
    int off = 0;
    for (int k = 0; k < nins; k++) {
        uint8_t* p = src + off;
        int len = ins[k].len;
        switch (ins[k].kind) {
        case I_PLAIN:
            o.insert(o.end(), p, p + len);
            break;
        case I_JCC8:
        case I_JCC32: {
            bool short8 = ins[k].kind == I_JCC8;
            if (short8 ? (len != 2 || (p[0] & 0xF0) != 0x70) : (len != 6 || p[0] != 0x0F || (p[1] & 0xF0) != 0x80)) {
                Log("%s: +%d is not a jcc\n", id, off); return nullptr;
            }
            uint8_t cc = short8 ? (p[0] & 0x0F) : (p[1] & 0x0F);
            uint8_t* tgt = short8 ? p + 2 + (int8_t)p[1] : Rel32Target(p, 2, 6);
            o.push_back(0x70 | (cc ^ 1));      // inverse condition skips the 14-byte jmp
            o.push_back(14);
            EmitJmp14(o, tgt);
            break;
        }
        case I_JMP8:
            if (len != 2 || p[0] != 0xEB) { Log("%s: +%d is not jmp8\n", id, off); return nullptr; }
            EmitJmp14(o, p + 2 + (int8_t)p[1]);
            break;
        case I_JMP32:
            if (len != 5 || p[0] != 0xE9) { Log("%s: +%d is not jmp32\n", id, off); return nullptr; }
            EmitJmp14(o, Rel32Target(p, 1, 5));
            break;
        case I_CALL32: {
            if (len != 5 || p[0] != 0xE8) { Log("%s: +%d is not call32\n", id, off); return nullptr; }
            const uint8_t c[8] = { 0xFF, 0x15, 2, 0, 0, 0, 0xEB, 8 };   // call [rip+2]; jmp +8; dq target
            o.insert(o.end(), c, c + 8);
            uint64_t a = (uint64_t)Rel32Target(p, 1, 5);
            o.insert(o.end(), (uint8_t*)&a, (uint8_t*)&a + 8);
            break;
        }
        case I_RIPLEA: {
            // REX.W 8D modrm(mod 00, rm 101) disp32
            if (len != 7 || (p[0] & 0xFB) != 0x48 || p[1] != 0x8D || (p[2] & 0xC7) != 0x05) {
                Log("%s: +%d is not lea r64,[rip+x]\n", id, off); return nullptr;
            }
            int reg = ((p[0] & 4) ? 8 : 0) | ((p[2] >> 3) & 7);
            o.push_back(0x48 | (reg >> 3));
            o.push_back(0xB8 + (reg & 7));
            uint64_t a = (uint64_t)Rel32Target(p, 3, 7);
            o.insert(o.end(), (uint8_t*)&a, (uint8_t*)&a + 8);
            break;
        }
        default:
            Log("%s: bad layout\n", id); return nullptr;
        }
        off += len;
    }
    if (off < 14) { Log("%s: window %d < 14 bytes\n", id, off); return nullptr; }
    if (g_dryRun) {   // printed so the layout can be compared against a disassembler
        Log("  LAYOUT %s %#llx", id, (unsigned long long)(src - g_game.base));
        for (int k = 0; k < nins; k++) Log(" %d:%d", ins[k].len, ins[k].kind);
        Log("\n");
    }
    EmitJmp14(o, src + off);
    uint8_t* t = PoolAlloc(o.size());
    if (!t) { Log("%s: out of trampoline memory\n", id); return nullptr; }
    memcpy(t, o.data(), o.size());
    FlushInstructionCache(GetCurrentProcess(), t, o.size());
    if (windowOut) *windowOut = off;
    return t;
}

bool WriteBytes(void* at, const void* bytes, size_t n) {
    if (g_dryRun) {
        if (g_game.Contains(at)) Log("  WRITE %#llx %zu\n", (unsigned long long)((uint8_t*)at - g_game.base), n);
        return true;
    }
    DWORD old;
    if (!VirtualProtect(at, n, PAGE_EXECUTE_READWRITE, &old)) return false;
    memcpy(at, bytes, n);
    VirtualProtect(at, n, old, &old);
    FlushInstructionCache(GetCurrentProcess(), at, n);
    return true;
}

struct SavedCode { uint8_t* at; int n; uint8_t bytes[64]; };
static std::vector<SavedCode> g_saved;   // original bytes under every jmp14, for UnhookFunction

bool WriteJmp14(const char* id, uint8_t* at, int window, void* to) {
    if (window < 14) { Log("%s: window too small\n", id); return false; }
    uint8_t b[64];
    if (window > (int)sizeof b) return false;
    SavedCode s{ at, window, {} };
    memcpy(s.bytes, at, window);
    g_saved.push_back(s);
    memset(b, 0xCC, window);
    b[0] = 0xFF; b[1] = 0x25; b[2] = b[3] = b[4] = b[5] = 0;
    uint64_t a = (uint64_t)to;
    memcpy(b + 6, &a, 8);
    if (!WriteBytes(at, b, window)) { Log("%s: write failed\n", id); return false; }
    return true;
}

bool HookFunction(const char* id, uint8_t* fn, const Ins* ins, int nins, void* detour, void** orig) {
    if (!fn) return false;
    int window = 0;
    uint8_t* t = BuildTrampoline(id, fn, ins, nins, &window);
    if (!t) return false;
    *orig = t;
    return WriteJmp14(id, fn, window, detour);
}

bool DetourSite(const char* id, uint8_t* site, const Ins* ins, int nins, void* stub, void** tramp) {
    return HookFunction(id, site, ins, nins, stub, tramp);
}

// ---------------------------------------------------------------- prologue decoder (native handlers only)
// The native handler entries are not known in advance (N_1), so their first 14+ bytes are decoded here. Only the
// instruction forms a clang/MSVC prologue uses are accepted; anything else fails the hook instead of guessing.
static int ModrmLen(const uint8_t* p, bool* rip) {   // p -> modrm; returns modrm + sib + disp length
    uint8_t m = p[0], mod = m >> 6, rm = m & 7;
    *rip = false;
    if (mod == 3) return 1;
    int n = 1;
    if (rm == 4) n++;                                // sib
    if (mod == 0 && rm == 5) { *rip = true; return n + 4; }
    if (mod == 0 && rm == 4 && (p[1] & 7) == 5) return n + 4;
    if (mod == 1) n += 1;
    if (mod == 2) n += 4;
    return n;
}

static bool DecodeOne(const uint8_t* p, Ins* out) {
    const uint8_t* s = p;
    bool rexw = false;
    if (*p == 0x66) p++;
    if ((*p & 0xF0) == 0x40) { rexw = (*p & 8) != 0; p++; }
    uint8_t op = *p++;
    bool rip = false;
    int len = 0;
    uint8_t kind = I_PLAIN;
    if (op >= 0x50 && op <= 0x5F) len = (int)(p - s);                                  // push/pop r
    else if (op == 0x89 || op == 0x8B || op == 0x31 || op == 0x33 || op == 0x85 || op == 0x29 || op == 0x2B ||
             op == 0x01 || op == 0x03 || op == 0x39 || op == 0x3B || op == 0x88 || op == 0x8A || op == 0x84 ||
             op == 0x63) {
        len = (int)(p - s) + ModrmLen(p, &rip);
        if (rip) return false;
    } else if (op == 0x8D) {                                                             // lea
        len = (int)(p - s) + ModrmLen(p, &rip);
        if (rip) { if (len != 7 || !rexw) return false; kind = I_RIPLEA; }
    } else if (op == 0x83 || op == 0xC6 || op == 0x80) {                                 // grp1 imm8, mov r/m8 imm8
        len = (int)(p - s) + ModrmLen(p, &rip) + 1;
        if (rip) return false;
    } else if (op == 0x81 || op == 0xC7) {                                               // grp1 imm32, mov r/m imm32
        len = (int)(p - s) + ModrmLen(p, &rip) + 4;
        if (rip) return false;
    } else if (op >= 0xB8 && op <= 0xBF) len = (int)(p - s) + (rexw ? 8 : 4);            // mov r, imm
    else if (op == 0x0F && (*p == 0x28 || *p == 0x29 || *p == 0x10 || *p == 0x11 || *p == 0xB6 || *p == 0xB7)) {
        p++;
        len = (int)(p - s) + ModrmLen(p, &rip);
        if (rip) return false;
    } else if (op == 0xE9 && p - s == 1) { len = 5; kind = I_JMP32; }
    else if (op == 0xE8 && p - s == 1) { len = 5; kind = I_CALL32; }
    else return false;
    out->len = (uint8_t)len;
    out->kind = kind;
    return true;
}

bool HookFunctionAuto(const char* id, uint8_t* fn, void* detour, void** orig) {
    Ins ins[16];
    int n = 0, total = 0;
    while (total < 14) {
        if (n == 16 || !DecodeOne(fn + total, &ins[n])) {
            Log("%s: cannot decode +%d (%02x %02x %02x)\n", id, total, fn[total], fn[total + 1], fn[total + 2]);
            return false;
        }
        if (ins[n].kind == I_JMP32 && total == 0) {   // a thunk: follow it
            return HookFunctionAuto(id, Rel32Target(fn, 1, 5), detour, orig);
        }
        if (ins[n].kind == I_JMP32 && total + ins[n].len < 14) {   // tail jump: the patch would run past the end
            Log("%s: function ends (jmp) at +%d, too short to hook\n", id, total + ins[n].len);
            return false;
        }
        total += ins[n++].len;
    }
    return HookFunction(id, fn, ins, n, detour, orig);
}

bool UnhookFunction(uint8_t* fn) {
    for (auto it = g_saved.begin(); it != g_saved.end(); ++it) {
        if (it->at != fn) continue;
        bool ok = WriteBytes(fn, it->bytes, it->n);
        g_saved.erase(it);   // the trampoline stays allocated: another thread may still be inside it
        return ok;
    }
    return false;
}
