// Microphone to queue: capture, resample to 16 kHz, cut 20 ms frames, gate on speech, encode Opus with WebCodecs
// (or, where the browser has no Opus encoder, collect each utterance as a WAV for the import route), and store
// the result in the queue. Nothing here touches the network.

import { CODEC_OPUS_FS320, FRAME_MS, FRAME_SAMPLES, SAMPLE_RATE, encodeChunk, encodeWav, splitFrames } from './chunk.js';
import { Framer, Resampler, SpeechGate, rms, toInt16 } from './audio.js';

const ENCODER_CONFIG = {
  codec: 'opus',
  sampleRate: SAMPLE_RATE,
  numberOfChannels: 1,
  bitrate: 24000,
  opus: { frameDuration: FRAME_MS * 1000, application: 'voip', signal: 'voice' },
};

// A long utterance is stored in pieces of this many frames (10 s), so a closed tab loses little.
const FLUSH_FRAMES = 500;

export async function opusEncoderAvailable() {
  if (typeof AudioEncoder === 'undefined' || typeof AudioData === 'undefined') {
    return false;
  }
  try {
    return (await AudioEncoder.isConfigSupported(ENCODER_CONFIG)).supported === true;
  } catch {
    return false;
  }
}

export class Recorder {
  constructor({ store, onLevel = () => {}, onQueued = () => {}, onError = () => {} }) {
    this.store = store;
    this.onLevel = onLevel;
    this.onQueued = onQueued;
    this.onError = onError;
    this.running = false;
  }

  async start() {
    this.mode = (await opusEncoderAvailable()) ? 'opus' : 'wav';
    this.stream = await navigator.mediaDevices.getUserMedia({
      audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true, autoGainControl: true },
    });
    try {
      this.context = new AudioContext({ sampleRate: SAMPLE_RATE });
    } catch {
      this.context = new AudioContext();
    }
    await this.context.audioWorklet.addModule('worklet.js');

    this.session = crypto.randomUUID();
    this.nextSeq = 0;
    this.index = 0;
    this.startWall = null;
    this.resampler = new Resampler(this.context.sampleRate);
    this.framer = new Framer();
    this.gate = new SpeechGate();
    this.pending = [];
    this.pcm = [];
    this.chain = Promise.resolve();
    this.sendingBefore = false;

    if (this.mode === 'opus') {
      this.encoder = new AudioEncoder({
        output: (chunk) => {
          const data = new Uint8Array(chunk.byteLength);
          chunk.copyTo(data);
          this.pending.push({ timeMs: this.startWall + chunk.timestamp / 1000, data });
        },
        error: (error) => this.onError(error),
      });
      this.encoder.configure(ENCODER_CONFIG);
    }

    const source = this.context.createMediaStreamSource(this.stream);
    this.node = new AudioWorkletNode(this.context, 'nytka-capture');
    this.node.port.onmessage = (event) => this.#block(event.data);
    const mute = this.context.createGain();
    mute.gain.value = 0;
    source.connect(this.node).connect(mute).connect(this.context.destination);
    await this.context.resume();
    this.running = true;
    await this.#holdScreen();
  }

  async stop() {
    this.running = false;
    this.node?.disconnect();
    this.stream?.getTracks().forEach((track) => track.stop());
    await this.context?.close();
    await this.wakeLock?.release().catch(() => {});
    this.chain = this.chain.then(() => this.#flush());
    await this.chain;
    this.encoder?.close();
  }

  async #holdScreen() {
    try {
      this.wakeLock = await navigator.wakeLock?.request('screen');
    } catch {
      // A page that cannot hold the screen awake still records while it stays in front.
    }
  }

  #block(samples) {
    if (!this.running) {
      return;
    }
    this.startWall ??= Date.now() - (samples.length / this.context.sampleRate) * 1000;
    for (const frame of this.framer.push(this.resampler.push(samples))) {
      const index = this.index++;
      this.onLevel(rms(frame));
      for (const { frame: kept, index: keptIndex } of this.gate.push(frame, index)) {
        this.#keep(kept, keptIndex);
      }
      if (this.sendingBefore && !this.gate.sending) {
        this.chain = this.chain.then(() => this.#flush());
      }
      this.sendingBefore = this.gate.sending;
    }
  }

  #keep(frame, index) {
    const pcm = toInt16(frame);
    if (this.mode === 'opus') {
      this.encoder.encode(new AudioData({
        format: 's16', sampleRate: SAMPLE_RATE, numberOfFrames: FRAME_SAMPLES, numberOfChannels: 1,
        timestamp: index * FRAME_MS * 1000, data: pcm,
      }));
    } else {
      if (this.pcm.length === 0) {
        this.pcmStart = this.startWall + index * FRAME_MS;
      }
      this.pcm.push(pcm);
    }
    this.sinceFlush = (this.sinceFlush ?? 0) + 1;
    if (this.sinceFlush >= FLUSH_FRAMES) {
      this.chain = this.chain.then(() => this.#flush());
    }
  }

  async #flush() {
    this.sinceFlush = 0;
    try {
      if (this.mode === 'opus') {
        await this.encoder.flush();
        for (const run of splitFrames(this.pending.splice(0))) {
          const body = encodeChunk({ session: this.session, firstSeq: this.nextSeq, frames: run });
          this.nextSeq += run.length;
          await this.store.add({ kind: 'chunk', body, codec: CODEC_OPUS_FS320 });
        }
      } else if (this.pcm.length > 0) {
        const samples = new Int16Array(this.pcm.length * FRAME_SAMPLES);
        this.pcm.splice(0).forEach((part, i) => samples.set(part, i * FRAME_SAMPLES));
        await this.store.add({ kind: 'wav', body: encodeWav(samples), startedAt: new Date(this.pcmStart).toISOString() });
      }
      this.onQueued();
    } catch (error) {
      this.onError(error);
    }
  }
}
