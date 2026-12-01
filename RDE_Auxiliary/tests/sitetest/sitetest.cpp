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
    GetFileSizeEx(f, &sz);
    uint8_t* buf = (uint8_t*)VirtualAlloc(nullptr, (size_t)sz.QuadPart + 0x10000000, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
    DWORD got = 0;
    for (LONGLONG off = 0; off < sz.QuadPart;) {
        LONGLONG left = sz.QuadPart - off;
        DWORD n = (DWORD)(left < 0x10000000 ? left : 0x10000000);
        if (!ReadFile(f, buf + off, n, &got, nullptr) || got != n) { printf("read failed\n"); return 2; }
        off += n;
    }
    CloseHandle(f);
    // Map the sections at their RVAs like the loader (raw offsets differ: .text is at file 0x400, RVA 0x1000).
    auto nt = (IMAGE_NT_HEADERS64*)(buf + ((IMAGE_DOS_HEADER*)buf)->e_lfanew);
    size_t img = nt->OptionalHeader.SizeOfImage;
    uint8_t* map = (uint8_t*)VirtualAlloc(nullptr, img, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
    memcpy(map, buf, nt->OptionalHeader.SizeOfHeaders);
    auto sec = IMAGE_FIRST_SECTION(nt);
    for (int i = 0; i < nt->FileHeader.NumberOfSections; i++) {
        size_t n = sec[i].SizeOfRawData < sec[i].Misc.VirtualSize ? sec[i].SizeOfRawData : sec[i].Misc.VirtualSize;
        if (sec[i].PointerToRawData + n > (size_t)sz.QuadPart) n = (size_t)sz.QuadPart - sec[i].PointerToRawData;
        memcpy(map + sec[i].VirtualAddress, buf + sec[i].PointerToRawData, n);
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
    return 0;
}
