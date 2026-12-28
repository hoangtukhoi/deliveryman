# build bản quay phim (không đụng bản phát hành trong build/)
export SHIPPER_BUILD_DIR='F:\game\art\work\film\app'
/f/Unity/6000.7.0f1/Editor/Unity.exe -batchmode -quit -projectPath 'F:\game\unity\ShipperSaiGon' -executeMethod BuildWindows.Build -logFile 'F:\game\art\work\film\build.log'
grep "Build xong\|error CS\|Build lỗi" /f/game/art/work/film/build.log
