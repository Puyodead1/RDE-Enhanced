// Negative-path host. Its executable contains no GTA code or game data.
#include <windows.h>
#include <cstdio>
#include <cstdint>
int main() {
    HMODULE dll = LoadLibraryW(L".\\RDE_Auxiliary.asi");
    if (!dll) { printf("load failed %lu\n", GetLastError()); return 2; }
    auto init = (int (*)())GetProcAddress(dll, "InitializeSSR");
    auto connect = (int64_t (*)())GetProcAddress(dll, "ConnectSSR");
    auto disconnect = (void (*)(int64_t))GetProcAddress(dll, "DisconnectSSR");
    auto checked = (int (*)(int64_t))GetProcAddress(dll, "DisconnectSSRChecked");
    if (!init || !connect || !disconnect || !checked || !GetProcAddress(dll, "OncePerUiTick")) return 3;
    const bool inert = GetFileAttributesW(L"rdeaux.log") == INVALID_FILE_ATTRIBUTES;
    const auto first = connect();
    const auto result = init();
    const auto second = connect();
    disconnect(0);
    const auto cleanup = checked(0);
    const auto retry = init();
    printf("inert=%d before=%lld init=%d after=%lld retry=%d\n", inert, first, result, second, retry);
    FreeLibrary(dll);
    return inert && first < 0 && result < 0 && second < 0 && cleanup < 0 && retry < 0 ? 0 : 1;
}
