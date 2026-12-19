// Build once from the host's completed registration data. The registry must
// remain stable during collection. Only the published index is shared by callers.
#pragma once
#include "rde.h"
#include <cstring>
#include <map>
#include <mutex>
#include <set>

class NativeTable {
public:
    using Index = std::map<uint64_t, void*>;
    static constexpr size_t RootCount = 256;
    static constexpr size_t MaxChain = 4096;

    void Bind(const uint8_t* const* roots) {
        std::lock_guard<std::mutex> lock(mutex);
        if (published.empty()) source = roots;
    }

    // A null result leaves the next lookup free to try again. A successful
    // result stays immutable for the lifetime of this module.
    const Index* Get() noexcept {
        try {
            std::lock_guard<std::mutex> lock(mutex);
            if (!published.empty()) return &published;
            if (!source) return nullptr;
            Index pending;
            size_t buckets = 0;
            if (!Collect(pending, buckets)) return nullptr;
            published.swap(pending);
            Log("NativeAddr: %zu natives in %zu buckets\n", published.size(), buckets);
            return &published;
        } catch (...) {
            // Keep allocation and lock failures inside the native ABI.
            return nullptr;
        }
    }

private:
    std::mutex mutex;
    const uint8_t* const* source = nullptr;
    Index published;

    static bool Readable(const void* data, size_t bytes) {
        MEMORY_BASIC_INFORMATION region{};
        if (!data || !VirtualQuery(data, &region, sizeof region) || region.State != MEM_COMMIT ||
            (region.Protect & PAGE_GUARD)) return false;
        constexpr DWORD readable = PAGE_READONLY | PAGE_READWRITE | PAGE_WRITECOPY |
            PAGE_EXECUTE_READ | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY;
        if (!(region.Protect & readable)) return false;
        const auto offset = uintptr_t(data) - uintptr_t(region.BaseAddress);
        return offset < region.RegionSize && bytes <= region.RegionSize - offset;
    }

    static bool Invalid(const char* reason, size_t root) {
        Log("NativeAddr: rejected table (%s, root %zu)\n", reason, root);
        return false;
    }

    // Legacy bucket layout. The original address is part of each field's encoding.
    static uint32_t Word(const uint8_t* field) {
        uint32_t value;
        std::memcpy(&value, field, sizeof value);
        return value;
    }
    static uint32_t ObfGet32(const uint8_t* p) {
        return Word(p) ^ Word(p + 4) ^ uint32_t(uintptr_t(p));
    }
    static uint64_t ObfGet64(const uint8_t* p) {
        uint32_t x = Word(p + 8) ^ uint32_t(uintptr_t(p));
        return uint64_t(Word(p) ^ x) | (uint64_t(Word(p + 4) ^ x) << 32);
    }

    bool Collect(Index& pending, size_t& buckets) const {
        const uint8_t* roots[RootCount];
        if (!Readable(source, sizeof roots)) return Invalid("root array", 0);
        std::memcpy(roots, source, sizeof roots);
        constexpr size_t capacity = 7;
        constexpr size_t bucketSize = 0x54 + capacity * 0x10;
        for (size_t b = 0; b < RootCount; ++b) {
            std::set<const uint8_t*> visited;
            const uint8_t* node = roots[b];
            while (node) {
                if (visited.size() >= MaxChain) return Invalid("chain limit", b);
                if (!visited.insert(node).second) return Invalid("cycle", b);
                if (!Readable(node, bucketSize)) return Invalid("bucket range", b);
                ++buckets;
                const uint32_t count = ObfGet32(node + 0x48);
                if (count > capacity) return Invalid("count", b);
                for (uint32_t i = 0; i < count; ++i) {
                    const uint64_t hash = ObfGet64(node + 0x54 + 0x10 * i);
                    void* handler;
                    std::memcpy(&handler, node + 0x10 + sizeof(handler) * i, sizeof handler);
                    if (!hash || !handler || !g_game.InExec(handler)) return Invalid("entry", b);
                    auto [it, inserted] = pending.emplace(hash, handler);
                    if (!inserted && it->second != handler) return Invalid("conflicting hash", b);
                }
                node = reinterpret_cast<const uint8_t*>(ObfGet64(node));
            }
        }
        if (pending.empty()) return Invalid("empty table", 0);
        return true;
    }
};
