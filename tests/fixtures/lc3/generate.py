# Run: python3 -I tests/fixtures/lc3/generate.py src/Nytka.Audio/Native/liblc3.so tests/fixtures/lc3  (after scripts/fetch-liblc3.sh)
# Generates tests/fixtures/lc3/sine-440.lc3 (50 LC3 frames of 10 ms, 16 kHz, 40 bytes each) and sine-440.pcm
# (what liblc3 decodes them to, 16-bit little-endian mono), from a synthetic 440 Hz sine. No voice.
import ctypes, math, struct, sys
lib = ctypes.CDLL(sys.argv[1])
out = sys.argv[2]
RATE, FRAME_US, FRAMES, BYTES = 16000, 10000, 50, 40
lib.lc3_encoder_size.restype = ctypes.c_uint
lib.lc3_decoder_size.restype = ctypes.c_uint
lib.lc3_setup_encoder.restype = ctypes.c_void_p
lib.lc3_setup_decoder.restype = ctypes.c_void_p
lib.lc3_setup_encoder.argtypes = [ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_void_p]
lib.lc3_setup_decoder.argtypes = [ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_void_p]
lib.lc3_encode.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_void_p, ctypes.c_int, ctypes.c_int, ctypes.c_void_p]
lib.lc3_decode.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_int, ctypes.c_int, ctypes.c_void_p, ctypes.c_int]
enc_mem = ctypes.create_string_buffer(lib.lc3_encoder_size(FRAME_US, RATE))
dec_mem = ctypes.create_string_buffer(lib.lc3_decoder_size(FRAME_US, RATE))
enc = lib.lc3_setup_encoder(FRAME_US, RATE, 0, ctypes.addressof(enc_mem))
dec = lib.lc3_setup_decoder(FRAME_US, RATE, 0, ctypes.addressof(dec_mem))
n = RATE // 100
lc3, pcm = b"", b""
for f in range(FRAMES):
    samples = (ctypes.c_int16 * n)(*[int(8000 * math.sin(2 * math.pi * 440 * (f * n + i) / RATE)) for i in range(n)])
    frame = ctypes.create_string_buffer(BYTES)
    assert lib.lc3_encode(enc, 0, samples, 1, BYTES, frame) == 0
    decoded = (ctypes.c_int16 * n)()
    assert lib.lc3_decode(dec, frame, BYTES, 0, decoded, 1) == 0
    lc3 += frame.raw
    pcm += struct.pack("<%dh" % n, *decoded)
open(out + "/sine-440.lc3", "wb").write(lc3)
open(out + "/sine-440.pcm", "wb").write(pcm)
print(len(lc3), len(pcm))
