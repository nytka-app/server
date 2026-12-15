// The wire format of docs/specs/v0.1.md ("Wire format"): application/vnd.nytka.frames.v1, little-endian.
// Pure functions only, so a node test can run the same bytes the browser sends.

export const MEDIA_TYPE = 'application/vnd.nytka.frames.v1';
export const CODEC_OPUS_FS320 = 21;
export const SAMPLE_RATE = 16000;
export const FRAME_MS = 20;
export const FRAME_SAMPLES = 320;
export const HEADER_SIZE = 38;
export const RECORD_HEADER_SIZE = 6;
export const MAX_FRAMES = 1500;
export const MAX_BYTES = 512 * 1024;

/** The 16 bytes of a UUID in RFC 9562 order, which is the order its text is written in. */
export function uuidBytes(uuid) {
  const hex = uuid.replaceAll('-', '');
  if (!/^[0-9a-fA-F]{32}$/.test(hex)) {
    throw new Error('Not a UUID.');
  }
  const bytes = new Uint8Array(16);
  for (let i = 0; i < 16; i++) {
    bytes[i] = Number.parseInt(hex.slice(i * 2, i * 2 + 2), 16);
  }
  return bytes;
}

/**
 * One chunk: frames is [{ timeMs, data: Uint8Array }] in capture order, timeMs the capture time in ms since the
 * Unix epoch. Sequence numbers count delivered frames from firstSeq and have no holes.
 */
export function encodeChunk({ session, firstSeq, frames }) {
  if (frames.length === 0) {
    throw new Error('A chunk holds at least one frame.');
  }
  if (frames.length > MAX_FRAMES) {
    throw new Error(`A chunk holds at most ${MAX_FRAMES} frames.`);
  }
  const baseTime = frames[0].timeMs;
  let size = HEADER_SIZE;
  for (const frame of frames) {
    if (frame.data.length === 0 || frame.data.length > 0xffff) {
      throw new Error('A frame is 1 to 65535 bytes.');
    }
    size += RECORD_HEADER_SIZE + frame.data.length;
  }
  if (size > MAX_BYTES) {
    throw new Error(`A chunk may not exceed ${MAX_BYTES} bytes.`);
  }

  const out = new Uint8Array(size);
  const view = new DataView(out.buffer);
  out.set([0x4e, 0x59, 0x54, 0x4b], 0); // NYTK
  view.setUint8(4, 1);
  view.setUint8(5, CODEC_OPUS_FS320);
  out.set(uuidBytes(session), 6);
  view.setUint32(22, firstSeq, true);
  view.setBigInt64(26, BigInt(baseTime), true);
  view.setUint32(34, frames.length, true);
  let position = HEADER_SIZE;
  for (const frame of frames) {
    const offset = frame.timeMs - baseTime;
    if (offset < 0) {
      throw new Error('Frames must be in capture order.');
    }
    view.setUint32(position, offset, true);
    view.setUint16(position + 4, frame.data.length, true);
    out.set(frame.data, position + RECORD_HEADER_SIZE);
    position += RECORD_HEADER_SIZE + frame.data.length;
  }
  return out;
}

/** Cuts frames into runs that each fit one chunk. */
export function splitFrames(frames) {
  const runs = [];
  let run = [];
  let size = HEADER_SIZE;
  for (const frame of frames) {
    const next = RECORD_HEADER_SIZE + frame.data.length;
    if (run.length > 0 && (run.length >= MAX_FRAMES || size + next > MAX_BYTES)) {
      runs.push(run);
      run = [];
      size = HEADER_SIZE;
    }
    run.push(frame);
    size += next;
  }
  if (run.length > 0) {
    runs.push(run);
  }
  return runs;
}

/** A 16 kHz mono 16-bit WAV, the body POST /api/v1/import/audio takes where the browser cannot encode Opus. */
export function encodeWav(samples) {
  const out = new Uint8Array(44 + samples.length * 2);
  const view = new DataView(out.buffer);
  const text = (at, value) => out.set([...value].map((c) => c.charCodeAt(0)), at);
  text(0, 'RIFF');
  view.setUint32(4, 36 + samples.length * 2, true);
  text(8, 'WAVE');
  text(12, 'fmt ');
  view.setUint32(16, 16, true);
  view.setUint16(20, 1, true);
  view.setUint16(22, 1, true);
  view.setUint32(24, SAMPLE_RATE, true);
  view.setUint32(28, SAMPLE_RATE * 2, true);
  view.setUint16(32, 2, true);
  view.setUint16(34, 16, true);
  text(36, 'data');
  view.setUint32(40, samples.length * 2, true);
  for (let i = 0; i < samples.length; i++) {
    view.setInt16(44 + i * 2, samples[i], true);
  }
  return out;
}
