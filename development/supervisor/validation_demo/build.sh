#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
rm -rf -- build/src
rm -f -- build/*.o build/xrd
mkdir -p build
cd build
cp -r ../model_06/src .
cd src
sed -i 's|math/math.h|XRDmath.h|g;s|phys/phys.h|XRDphys.h|g' $(grep -rlE 'math/math.h|phys/phys.h' --include='*.cpp' --include='*.h' .)
sed -i -E 's/photon\.pos\b/photon.pos_/g;s/photon\.dir\b/photon.dir_/g;s/photon\.energy\b/photon.en_/g' detector/Pilatus3R1M/pilatus.cpp tracer/tracer.cpp
sed -i 's/phys::Rate MAXIMUM_FRAME_RATE = 5_Hz/double MAXIMUM_FRAME_RATE = 5.0/' detector/Pilatus3R1M/pilatus.h
cd ..
find src -name '*.cpp' | sort -r | xargs -P "${JOBS:-3}" -n1 sh -c 'g++ -std=c++20 -pthread -O0 -include bits/stdc++.h -I../model_06/include -Isrc -Isrc/math -Isrc/phys -Isrc/sample -Isrc/sample/geometry/CSG/primitives -Isrc/sample/geometry -Isrc/sample/material -c "$0" -o "$(echo "$0"|tr / _).o"'
g++ -pthread ./*.o -o xrd
