import assert from 'node:assert/strict';
import { test } from 'node:test';
import { FRAME_SAMPLES } from '../../src/Nytka.Server/WebRecorder/assets/chunk.js';
import { Framer, Resampler, SpeechGate, rms } from '../../src/Nytka.Server/WebRecorder/assets/audio.js';

const tone = (rate, seconds, amplitude = 0.3) =>
  Float32Array.from({ length: Math.round(rate * seconds) }, (_, i) => amplitude * Math.sin((2 * Math.PI * 440 * i) / rate));

test('a 48 kHz tone becomes the same tone at 16 kHz, whatever the block size', () => {
  const input = tone(48000, 1);
  const whole = new Resampler(48000).push(input);
  const parts = new Resampler(48000);
  const pieces = [];
  for (let at = 0; at < input.length; at += 441) {
    pieces.push(...parts.push(input.subarray(at, at + 441)));
  }
  assert.ok(Math.abs(whole.length - 16000) <= 1);
  assert.ok(Math.abs(pieces.length - whole.length) <= 1);
  for (let i = 1; i < whole.length - 1; i++) {
    assert.ok(Math.abs(whole[i] - pieces[i]) < 1e-4, `sample ${i}`);
    assert.ok(Math.abs(whole[i] - 0.3 * Math.sin((2 * Math.PI * 440 * i) / 16000)) < 0.02, `shape ${i}`);
  }
});

test('a 16 kHz input passes through', () => {
  const input = tone(16000, 0.1);
  assert.deepEqual(new Resampler(16000).push(input), input);
});

test('the framer yields whole 20 ms frames and keeps the rest', () => {
  const framer = new Framer();
  assert.equal(framer.push(new Float32Array(FRAME_SAMPLES - 1)).length, 0);
  const frames = framer.push(new Float32Array(FRAME_SAMPLES + 1));
  assert.equal(frames.length, 2);
  assert.ok(frames.every((frame) => frame.length === FRAME_SAMPLES));
});

function run(gate, parts) {
  const sent = [];
  let index = 0;
  for (const [amplitude, frames] of parts) {
    for (let i = 0; i < frames; i++, index++) {
      const frame = Float32Array.from({ length: FRAME_SAMPLES }, (_, s) => amplitude * Math.sin(s / 3) + (index % 2 ? 1 : -1) * 0.0002);
      sent.push(...gate.push(frame, index).map((entry) => entry.index));
    }
  }
  return sent;
}

test('the gate sends speech with its preroll and hangover and nothing else', () => {
  const sent = run(new SpeechGate({ hangoverMs: 100, prerollMs: 60 }), [[0.001, 100], [0.3, 50], [0.001, 100]]);
  assert.equal(sent[0], 97); // three frames of preroll before speech starts at 100
  assert.equal(sent.at(-1), 154); // five frames of hangover after speech ends at 149
  assert.equal(sent.length, 3 + 50 + 5);
  assert.deepEqual(sent, [...sent].sort((a, b) => a - b));
});

test('a steady loud room is not speech once the gate has learned it', () => {
  const sent = run(new SpeechGate(), [[0.05, 300]]);
  assert.equal(sent.length, 0);
});

test('a pause shorter than the hangover keeps one utterance without repeating frames', () => {
  const sent = run(new SpeechGate({ hangoverMs: 400, prerollMs: 100 }), [[0.001, 50], [0.3, 20], [0.001, 10], [0.3, 20], [0.001, 50]]);
  assert.equal(new Set(sent).size, sent.length);
  assert.equal(sent.filter((i) => i >= 70 && i < 80).length, 10);
});

test('rms of silence is zero', () => {
  assert.equal(rms(new Float32Array(320)), 0);
});
