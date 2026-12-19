// Shared binary layout with SixStar.Objects.Unsafe.
#pragma once
#include <cstddef>
#include <cstdint>
#include <iterator>

struct DispatchEntity { int handle, type, vehicle, tag; };
#pragma pack(push, 1)
struct RoadblockData {                         // 0xb4 bytes, layout read by SixStarResponse AuxRoadblockData
    uint8_t isSpikeStrip, pedCount, vehicleCount, propCount;
    int peds[4];                               // +0x04
    int vehicles[4];                           // +0x14
    int objects[5];                            // +0x24
    int target;                                // +0x38
    float distance;                            // +0x3c
    uint8_t center[16];                        // +0x40
    uint8_t spawnPoints[0x60];                 // +0x50
    int vehicleSetHash;                        // +0xb0

    bool ValidCounts() const {
        return pedCount <= std::size(peds) && vehicleCount <= std::size(vehicles) &&
               propCount <= std::size(objects);
    }
};
#pragma pack(pop)
static_assert(sizeof(RoadblockData) == 0xb4, "roadblock size");
static_assert(sizeof(DispatchEntity) == 16 && offsetof(DispatchEntity, tag) == 12);
static_assert(offsetof(RoadblockData, peds) == 4 && offsetof(RoadblockData, vehicles) == 20);
static_assert(offsetof(RoadblockData, objects) == 36 && offsetof(RoadblockData, target) == 56);
static_assert(offsetof(RoadblockData, distance) == 60 && offsetof(RoadblockData, center) == 64);
static_assert(offsetof(RoadblockData, spawnPoints) == 80 && offsetof(RoadblockData, vehicleSetHash) == 176);
