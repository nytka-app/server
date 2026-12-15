// Turns what the microphone gives (float blocks at the device's rate) into 20 ms frames of 16 kHz samples, and
// decides which frames are speech. Pure, so a node test drives it with synthetic signals.

import { FRAME_MS, FRAME_SAMPLES, SAMPLE_RATE } from './chunk.js';

/** Converts blocks from `inputRate` to 16 kHz by linear interpolation, keeping its place across blocks. */
export class Resampler {
  constructor(inputRate) {
    this.step = inputRate / SAMPLE_RATE;
    this.position = 0; // in samples of the joined history, whose first sample is the previous block's last
    this.last = null;
  }

  push(block) {
    if (this.step === 1) {
      return Float32Array.from(block);
    }
    if (block.length === 0) {
      return new Float32Array(0);
    }
    const joined = new Float32Array(block.length + 1);
    joined[0] = this.last ?? block[0];
    joined.set(block, 1);
    const out = [];
    while (Math.floor(this.position) + 1 < joined.length) {
      const index = Math.floor(this.position);
      const fraction = this.position - index;
      out.push(joined[index] + (joined[index + 1] - joined[index]) * fraction);
      this.position += this.step;
    }
    this.position -= joined.length - 1;
    this.last = block[block.length - 1];
    return Float32Array.from(out);
  }
}

/** Cuts a stream of samples into frames of exactly FRAME_SAMPLES. */
export class Framer {
  constructor() {
    this.pending = new Float32Array(0);
  }

  push(samples) {
    const all = new Float32Array(this.pending.length + samples.length);
    all.set(this.pending);
    all.set(samples, this.pending.length);
    const frames = [];
    let at = 0;
    for (; at + FRAME_SAMPLES <= all.length; at += FRAME_SAMPLES) {
      frames.push(all.slice(at, at + FRAME_SAMPLES));
    }
    this.pending = all.slice(at);
    return frames;
  }
}

export function toInt16(frame) {
  const out = new Int16Array(frame.length);
  for (let i = 0; i < frame.length; i++) {
    out[i] = Math.round(Math.max(-1, Math.min(1, frame[i])) * 32767);
  }
  return out;
}

export function rms(frame) {
  let sum = 0;
  for (const sample of frame) {
    sum += sample * sample;
  }
  return Math.sqrt(sum / Math.max(frame.length, 1));
}

/**
 * Energy gate that follows the room. The noise floor is a slow average of the frames it called silence, so a
 * fan or a street sets its own threshold; speech is a frame well above that floor. A frame goes out when it is
 * speech, when it follows speech within `hangoverMs`, or when it is one of the `prerollMs` before speech began,
 * so the first syllable survives. The server's own VAD makes the final cut; this one only saves upload.
 * The ratio, hangover and preroll are starting values until measured on real rooms.
 */
export class SpeechGate {
  constructor({ ratio = 3, hangoverMs = 800, prerollMs = 200, minimumFloor = 0.0005 } = {}) {
    this.ratio = ratio;
    this.hangover = Math.ceil(hangoverMs / FRAME_MS);
    this.preroll = Math.ceil(prerollMs / FRAME_MS);
    this.minimumFloor = minimumFloor;
    this.floor = null;
    this.sending = false;
    this.quiet = 0;
    this.recent = [];
  }

  /** Takes frame number `index`; returns the [{ frame, index }] to send: none while quiet, the preroll plus this frame at an onset. */
  push(frame, index) {
    const level = rms(frame);
    this.floor ??= Math.max(level, this.minimumFloor);
    const speech = level > this.floor * this.ratio;
    if (!speech) {
      this.floor = Math.max(this.floor * 0.98 + level * 0.02, this.minimumFloor);
    }

    const entry = { frame, index };
    if (speech) {
      const out = this.sending ? [entry] : [...this.recent, entry];
      this.sending = true;
      this.quiet = 0;
      this.recent = [];
      return out;
    }

    this.quiet += 1;
    if (this.sending && this.quiet <= this.hangover) {
      return [entry];
    }
    this.sending = false;
    this.recent.push(entry);
    if (this.recent.length > this.preroll) {
      this.recent.shift();
    }
    return [];
  }
}
