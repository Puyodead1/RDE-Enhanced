// Offline check: runs every Init_* against a dumped Enhanced exe with g_dryRun set (patterns, layouts and
// trampolines are built, game memory is never written). The dump (a decrypted GTA5_Enhanced.exe) is mapped
// section by section at its RVAs, since raw file offsets don't equal RVAs.
// usage: sitetest.exe <dump.exe>
#include "rde.h"
#include <stdio.h>

int wmain(int argc, wchar_t** argv) {
    if (argc < 2) { printf("usage: sitetest <dump.exe>\n"); return 2; }
    HANDLE f = CreateFileW(argv[1], GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, 0, nullptr);
    if (f == INVALID_HANDLE_VALUE) { printf("cannot open\n"); return 2; }
    LARGE_INTEGER sz;
    if (!GetFileSizeEx(f, &sz) || sz.QuadPart < (LONGLONG)sizeof(IMAGE_DOS_HEADER) ||
        sz.QuadPart > 0x40000000) { CloseHandle(f); puts("invalid file size"); return 2; }
    uint8_t* buf = (uint8_t*)VirtualAlloc(nullptr, (size_t)sz.QuadPart, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
    if (!buf) { CloseHandle(f); return 2; }
    DWORD got = 0;
    for (LONGLONG off = 0; off < sz.QuadPart;) {
        LONGLONG left = sz.QuadPart - off;
        DWORD n = (DWORD)(left < 0x10000000 ? left : 0x10000000);
        if (!ReadFile(f, buf + off, n, &got, nullptr) || got != n) { printf("read failed\n"); return 2; }
        off += n;
    }
    CloseHandle(f);
    // Map the sections at their RVAs like the loader (raw offsets differ: .text is at file 0x400, RVA 0x1000).
    auto invalid = [] { puts("invalid PE layout"); return 2; };
    const auto dos = (IMAGE_DOS_HEADER*)buf;
    const size_t size = (size_t)sz.QuadPart;
    auto fits = [](size_t off, size_t count, size_t limit) { return off <= limit && count <= limit - off; };
    if (dos->e_magic != IMAGE_DOS_SIGNATURE || dos->e_lfanew < (LONG)sizeof(*dos) ||
        !fits(dos->e_lfanew, sizeof(IMAGE_NT_HEADERS64), size)) return invalid();
    auto nt = (IMAGE_NT_HEADERS64*)(buf + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE || nt->FileHeader.Machine != IMAGE_FILE_MACHINE_AMD64 ||
        nt->OptionalHeader.Magic != IMAGE_NT_OPTIONAL_HDR64_MAGIC ||
        nt->FileHeader.SizeOfOptionalHeader != sizeof(IMAGE_OPTIONAL_HEADER64)) return invalid();
    const size_t img = nt->OptionalHeader.SizeOfImage;
    const size_t headers = nt->OptionalHeader.SizeOfHeaders;
    const unsigned count = nt->FileHeader.NumberOfSections;
    auto sec = IMAGE_FIRST_SECTION(nt);
    if (!count || count > 96 || img > 0x40000000 || headers > size || headers > img ||
        !fits((uint8_t*)sec - buf, count * sizeof(*sec), headers)) return invalid();
    for (unsigned i = 0; i < count; ++i) {
        size_t raw = sec[i].SizeOfRawData;
        size_t vs = sec[i].Misc.VirtualSize ? sec[i].Misc.VirtualSize : raw;
        if ((raw && !fits(sec[i].PointerToRawData, raw, size)) || sec[i].VirtualAddress < headers ||
            !fits(sec[i].VirtualAddress, vs, img)) return invalid();
    }
    uint8_t* map = (uint8_t*)VirtualAlloc(nullptr, img, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
    if (!map) return 2;
    memcpy(map, buf, headers);
    for (unsigned i = 0; i < count; ++i) {
        size_t n = sec[i].SizeOfRawData;
        if (sec[i].Misc.VirtualSize && n > sec[i].Misc.VirtualSize) n = sec[i].Misc.VirtualSize;
        if (n) memcpy(map + sec[i].VirtualAddress, buf + sec[i].PointerToRawData, n);
    }
    VirtualFree(buf, 0, MEM_RELEASE);
    buf = map;
    if (!GameImageInit(buf)) { printf("not a PE image\n"); return 2; }
    g_dryRun = true;
    bool ok = RdeInitAll();
    // Resolved game pointers (rel32 targets), for checking by hand against a disassembly.
    auto rva = [&](const void* p) { return p ? (unsigned long long)((const uint8_t*)p - buf) : 0ull; };
    printf("GetScriptGuid          %#llx\n", rva((void*)game::GetScriptGuid));
    printf("ResetDefaultMotivation %#llx\n", rva((void*)game::ResetDefaultMotivation));
    printf("GetModelInfo           %#llx\n", rva((void*)game::GetModelInfo));
    printf("IsModelIndexValid      %#llx\n", rva((void*)game::IsModelIndexValid));
    printf("SetIntelHash           %#llx\n", rva((void*)game::SetIntelHash));
    printf("GetActiveThread        %#llx\n", rva((void*)game::GetActiveThread));
    printf("commandBuckets         %#llx\n", rva(game::commandBuckets));
    printf("GetLocalPlayerPed      %#llx\n", rva((void*)game::GetLocalPlayerPed));
    printf("serviceEntries         %#llx\n", rva(game::serviceEntries));
    printf("dispatchServices       %#llx\n", rva(game::dispatchServices));
    printf("RESULT: %s\n", ok ? "all modules ok" : "some modules FAILED");
    return ok ? 0 : 1;
}
