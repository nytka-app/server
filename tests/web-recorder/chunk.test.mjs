// The encoder must write the bytes ChunkFormat.Read parses: tests/fixtures/web-recorder/chunk.bin is what this
// file produces from frames.json (UPDATE_FIXTURES=1 rewrites it), and WebRecorderTests (.NET) uploads that very
// file to a running server.
import assert from 'node:assert/strict';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { test } from 'node:test';
import { HEADER_SIZE, MAX_FRAMES, encodeChunk, encodeWav, splitFrames, uuidBytes } from '../../src/Nytka.Server/WebRecorder/assets/chunk.js';

const fixtures = new URL('../fixtures/web-recorder/', import.meta.url);
const sample = JSON.parse(readFileSync(new URL('frames.json', fixtures), 'utf8'));
const frames = sample.frames.map((f) => ({ timeMs: f.timeMs, data: Uint8Array.from(Buffer.from(f.hex, 'hex')) }));

test('the encoder reproduces the committed chunk byte for byte', () => {
  const bytes = encodeChunk({ session: sample.session, firstSeq: sample.firstSeq, frames });
  const golden = new URL('chunk.bin', fixtures);
  if (process.env.UPDATE_FIXTURES === '1' || !existsSync(golden)) {
    writeFileSync(golden, bytes);
  }
  assert.deepEqual(Buffer.from(bytes), readFileSync(golden));
});

test('the header carries magic, version, codec, session, sequence, base time and count', () => {
  const bytes = encodeChunk({ session: sample.session, firstSeq: 7, frames });
  const view = new DataView(bytes.buffer);
  assert.equal(Buffer.from(bytes.subarray(0, 4)).toString('ascii'), 'NYTK');
  assert.equal(bytes[4], 1);
  assert.equal(bytes[5], 21);
  assert.deepEqual([...bytes.subarray(6, 22)], [...uuidBytes(sample.session)]);
  assert.equal(bytes[6], 0x6f); // RFC 9562 order: the text's first byte first
  assert.equal(view.getUint32(22, true), 7);
  assert.equal(view.getBigInt64(26, true), BigInt(frames[0].timeMs));
  assert.equal(view.getUint32(34, true), frames.length);
  assert.equal(view.getUint32(HEADER_SIZE, true), 0);
  assert.equal(view.getUint16(HEADER_SIZE + 4, true), frames[0].data.length);
  assert.equal(view.getUint32(HEADER_SIZE + 6 + frames[0].data.length, true), frames[1].timeMs - frames[0].timeMs);
});

test('an empty chunk, an out-of-order frame and an oversize chunk are refused', () => {
  assert.throws(() => encodeChunk({ session: sample.session, firstSeq: 0, frames: [] }));
  assert.throws(() => encodeChunk({ session: sample.session, firstSeq: 0, frames: [frames[1], frames[0]] }));
  const oversize = Array.from({ length: 9 }, (_, i) => ({ timeMs: i * 20, data: new Uint8Array(0xffff) }));
  assert.throws(() => encodeChunk({ session: sample.session, firstSeq: 0, frames: oversize }));
});

test('splitFrames cuts at the frame limit and at the byte limit', () => {
  const many = Array.from({ length: MAX_FRAMES * 2 + 1 }, (_, i) => ({ timeMs: i * 20, data: new Uint8Array(10) }));
  assert.deepEqual(splitFrames(many).map((run) => run.length), [MAX_FRAMES, MAX_FRAMES, 1]);
  const fat = Array.from({ length: 20 }, (_, i) => ({ timeMs: i * 20, data: new Uint8Array(60000) }));
  for (const run of splitFrames(fat)) {
    assert.doesNotThrow(() => encodeChunk({ session: sample.session, firstSeq: 0, frames: run }));
  }
  assert.equal(splitFrames(fat).flat().length, 20);
});

test('encodeWav writes a 16 kHz mono 16-bit WAV', () => {
  const wav = encodeWav(Int16Array.from([1, -2, 3]));
  const view = new DataView(wav.buffer);
  assert.equal(Buffer.from(wav.subarray(0, 4)).toString(), 'RIFF');
  assert.equal(view.getUint32(24, true), 16000);
  assert.equal(view.getUint16(22, true), 1);
  assert.equal(view.getUint16(34, true), 16);
  assert.equal(view.getUint32(40, true), 6);
  assert.equal(view.getInt16(46, true), -2);
});
