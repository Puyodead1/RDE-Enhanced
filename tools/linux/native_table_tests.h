#pragma once
#include "native_table.h"
#include <atomic>
#include <cassert>
#include <cstdio>
#include <thread>
#include <vector>

namespace table_test {
// Synthetic records are address-dependent, so construct them in their final storage.
// The test supplies a simulated GameImage range and never calls a handler.
struct Bucket {
    uint8_t data[0xc4]{};

    Bucket() { Next(nullptr); Count(0); }
    Bucket(const Bucket&) = delete;
    Bucket& operator=(const Bucket&) = delete;

    void Put(size_t offset, uint32_t value) {
        std::memcpy(data + offset, &value, sizeof value);
    }
    void Field(size_t offset, uint64_t value) {
        const uint32_t salt = 0x12345678;
        const auto mask = uint32_t(uintptr_t(data + offset)) ^ salt;
        Put(offset, uint32_t(value) ^ mask);
        Put(offset + 4, uint32_t(value >> 32) ^ mask);
        Put(offset + 8, salt);
    }
    void Next(const void* next) { Field(0, uintptr_t(next)); }
    void Count(uint32_t count) { Put(0x48, count ^ uint32_t(uintptr_t(data + 0x48))); }
    void Entry(uint64_t key, void* target, size_t i = 0) {
        assert(i < 7);
        Field(0x54 + 16 * i, key);
        std::memcpy(data + 0x10 + sizeof(target) * i, &target, sizeof target);
        Count(uint32_t(i + 1));
    }
};

static void Run(uint8_t* target) {
    NativeTable table;
    const uint8_t* roots[NativeTable::RootCount]{};
    assert(!table.Get());
    table.Bind(roots);
    assert(!table.Get());
    Bucket first, last;
    roots[0] = first.data;
    roots[255] = last.data;
    first.Entry(1, target);
    last.Count(8);
    assert(!table.Get());
    first.Entry(2, target);
    last.Entry(3, target + 1);
    last.Next(last.data);
    assert(!table.Get());
    last.Next(first.data);
    first.Next(last.data);
    assert(!table.Get());
    first.Next(nullptr);
    last.Next(nullptr);
    puts("PASS native_table_empty_late_invalid_count_and_cycles");

    auto blocked = VirtualAlloc(nullptr, 4096, MEM_RESERVE | MEM_COMMIT, PAGE_NOACCESS);
    assert(blocked);
    last.Next(blocked);
    assert(!table.Get());
    last.Next(nullptr);
    table.Bind(static_cast<const uint8_t* const*>(blocked));
    assert(!table.Get());
    table.Bind(roots);
    assert(VirtualFree(blocked, 0, MEM_RELEASE));
    last.Entry(3, nullptr);
    assert(!table.Get());
    last.Entry(3, &last);
    assert(!table.Get());
    last.Entry(0, target);
    assert(!table.Get());
    last.Entry(2, target + 1);
    assert(!table.Get());
    puts("PASS native_table_unreadable_root_link_invalid_entries_and_conflict");

    last.Entry(3, target + 1);
    auto index = table.Get();
    assert(index && index->size() == 2 && index->count(1) == 0);
    assert(index->at(2) == target && index->at(3) == target + 1);
    last.Count(8);
    assert(table.Get() == index && index->size() == 2);
    puts("PASS native_table_retry_discards_partial_entries_and_freezes_result");

    NativeTable bounded;
    std::vector<Bucket> chain(NativeTable::MaxChain + 1);
    for (size_t i = 1; i < chain.size(); ++i) chain[i-1].Next(chain[i].data);
    roots[255] = chain[0].data;
    bounded.Bind(roots);
    assert(!bounded.Get());
    chain[NativeTable::MaxChain - 1].Next(nullptr);
    assert(bounded.Get() && bounded.Get()->size() == 1);
    puts("PASS native_table_chain_limit_and_exact_boundary");

    NativeTable shared;
    roots[255] = last.data;
    first.Next(chain[NativeTable::MaxChain - 1].data);
    for (size_t i = 0; i < 7; ++i) last.Entry(0x100000000ULL + i, target + 1, i);
    shared.Bind(roots);
    std::atomic<unsigned> ready{0};
    std::atomic<bool> start{false};
    std::thread workers[8];
    const NativeTable::Index* results[8]{};
    for (unsigned i = 0; i < 8; ++i) {
        workers[i] = std::thread([&, i] {
            ++ready;
            while (!start.load()) std::this_thread::yield();
            for (int pass = 0; pass < 100; ++pass) {
                const auto* value = shared.Get();
                assert(value && value->size() == 8 && value->at(0x100000006ULL) == target + 1);
                if (pass) assert(value == results[i]);
                results[i] = value;
            }
        });
    }
    while (ready.load() != 8) std::this_thread::yield();
    start = true;
    for (auto& worker : workers) worker.join();
    for (auto* result : results) assert(result == results[0]);
    puts("PASS native_table_concurrent_publication_and_full_bucket");
}
} // namespace table_test
